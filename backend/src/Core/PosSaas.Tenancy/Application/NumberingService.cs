// Document numbering (spec 5.3): per branch, per document type, per financial year, with a configurable prefix.
// Numbers come from one atomic upsert on tenancy.document_sequences, so concurrent sales never get the same number.
// Offline temporary numbers (spec 5.3, 5.14) arrive with offline mode in Phase 10.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Numbering;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record NumberingRuleResponse(
    string DocumentType, string Prefix, int Padding, bool IncludeBranchCode, bool IncludeFinancialYear, int FinancialYearStartMonth,
    // Today's financial-year label ("2627" or "2026") and the head office's code, to build examples.
    string CurrentFinancialYear, string HeadOfficeCode,
    // What the next number looks like at the head office today, e.g. "LD-BR1-2627-000001".
    string Example);

public sealed record UpdateNumberingRuleRequest(string Prefix, int Padding, bool IncludeBranchCode, bool IncludeFinancialYear);

public sealed record UpdateFinancialYearRequest(int StartMonth);

/// <summary>Every document type the modules register.</summary>
public sealed class DocumentTypeCatalog(IEnumerable<DocumentTypeSource> sources)
{
    public IReadOnlyList<DocumentTypeDefinition> All { get; } =
        sources.SelectMany(s => s.Types).GroupBy(t => t.Key).Select(g => g.First()).OrderBy(t => t.Key).ToList();

    public DocumentTypeDefinition? Find(string key) => All.FirstOrDefault(t => t.Key == key);
}

public sealed class NumberingService(AppDbContext db, ITenantContext context, DocumentTypeCatalog catalog, IAuditLog audit, TimeProvider clock)
    : IDocumentNumbers
{
    public static readonly Error UnknownType = Error.NotFound("numbering.unknown_type", "Unknown document type.");
    public static readonly Error BranchNotFound = Error.NotFound("branch.not_found", "Branch not found.");

    public async Task<List<NumberingRuleResponse>> ListAsync(CancellationToken ct)
    {
        var (company, settings) = await CompanyAndSettingsAsync(ct);
        var rules = await db.Set<NumberingRule>().ToDictionaryAsync(r => r.DocumentType, ct);
        var headOffice = await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Code).FirstOrDefaultAsync(ct) ?? "BR1";
        var year = NumberFormat.FinancialYear(NumberFormat.LocalDate(clock.GetUtcNow().UtcDateTime, company.Timezone), settings.FinancialYearStartMonth);

        return catalog.All.Select(t => ToResponse(RuleOrDefault(rules, t), settings, headOffice, year)).ToList();
    }

    public async Task<Result<NumberingRuleResponse>> UpdateAsync(string documentType, UpdateNumberingRuleRequest request, CancellationToken ct)
    {
        if (catalog.Find(documentType) is not { } type) return UnknownType;
        var errors = new ValidationErrors()
            .AddIf(!NumberFormat.IsValidPrefix(request.Prefix), "prefix", "validation.prefix")
            .AddIf(request.Padding is < NumberFormat.MinPadding or > NumberFormat.MaxPadding, "padding", "validation.invalid_value");
        if (errors.ToError() is { } invalid) return invalid;

        var rule = await db.Set<NumberingRule>().FirstOrDefaultAsync(r => r.DocumentType == documentType, ct);
        if (rule is null)
        {
            rule = new NumberingRule { DocumentType = type.Key };
            db.Add(rule);
        }
        var before = new { rule.Prefix, rule.Padding, rule.IncludeBranchCode, rule.IncludeFinancialYear };
        rule.Prefix = request.Prefix.Trim().ToUpperInvariant();
        rule.Padding = request.Padding;
        rule.IncludeBranchCode = request.IncludeBranchCode;
        rule.IncludeFinancialYear = request.IncludeFinancialYear;
        audit.Record(AuditActions.NumberingChanged, nameof(NumberingRule), rule.Id,
            new { documentType, before, after = new { rule.Prefix, rule.Padding, rule.IncludeBranchCode, rule.IncludeFinancialYear } });
        await db.SaveChangesAsync(ct);

        return (await ListAsync(ct)).Single(r => r.DocumentType == documentType);
    }

    /// <summary>Changes the month the financial year starts; numbering restarts at 1 in each new year label.</summary>
    public async Task<Result> UpdateFinancialYearAsync(UpdateFinancialYearRequest request, CancellationToken ct)
    {
        if (request.StartMonth is < 1 or > 12)
            return new ValidationErrors().Add("startMonth", "validation.invalid_value").ToError()!;
        var (_, settings) = await CompanyAndSettingsAsync(ct);
        var before = settings.FinancialYearStartMonth;
        settings.FinancialYearStartMonth = request.StartMonth;
        audit.Record(AuditActions.NumberingChanged, nameof(CompanySettings), settings.Id, new { financialYearStartMonth = new { before, after = request.StartMonth } });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<string> NextAsync(Guid branchId, string documentType, DateTime date, CancellationToken ct = default)
    {
        var type = catalog.Find(documentType) ?? throw new ArgumentException($"Unknown document type '{documentType}'.", nameof(documentType));
        var branchCode = await db.Set<Branch>().Where(b => b.Id == branchId).Select(b => b.Code).FirstOrDefaultAsync(ct)
            ?? throw new ArgumentException("Unknown branch.", nameof(branchId));
        var (company, settings) = await CompanyAndSettingsAsync(ct);
        var rule = RuleOrDefault(await db.Set<NumberingRule>().ToDictionaryAsync(r => r.DocumentType, ct), type);
        var year = NumberFormat.FinancialYear(NumberFormat.LocalDate(date, company.Timezone), settings.FinancialYearStartMonth);

        // A number without the year (e.g. supplier codes) never restarts: one counter for all years.
        var number = await IncrementAsync(branchId, type.Key, rule.IncludeFinancialYear ? year : AllYears, ct);
        return NumberFormat.Format(rule.Prefix, rule.IncludeBranchCode ? branchCode : null, rule.IncludeFinancialYear ? year : null, number, rule.Padding);
    }

    /// <summary>Counter key for numbers that do not include the financial year.</summary>
    public const string AllYears = "all";

    /// <summary>
    /// Atomically takes the next number: increments the key's row, or inserts it. A new yearly row starts at 1; a new
    /// all-years row starts after the highest number the type already used at the branch (yearly counters kept from
    /// before, so codes never repeat).
    /// </summary>
    private async Task<long> IncrementAsync(Guid branchId, string documentType, string year, CancellationToken ct)
    {
        var tenantId = context.TenantId;
        var id = Guid.CreateVersion7();
        var now = clock.GetUtcNow().UtcDateTime;
        var rows = await db.Database.SqlQuery<long>($"""
            INSERT INTO tenancy.document_sequences ("Id", "TenantId", "BranchId", "DocumentType", "FinancialYear", "LastNumber", "CreatedAt", "IsDeleted")
            VALUES ({id}, {tenantId}, {branchId}, {documentType}, {year},
                    CASE WHEN {year} = {AllYears}
                         THEN COALESCE((SELECT MAX(s."LastNumber") FROM tenancy.document_sequences s
                                        WHERE s."TenantId" = {tenantId} AND s."BranchId" = {branchId} AND s."DocumentType" = {documentType}), 0) + 1
                         ELSE 1 END,
                    {now}, FALSE)
            ON CONFLICT ("TenantId", "BranchId", "DocumentType", "FinancialYear")
            DO UPDATE SET "LastNumber" = document_sequences."LastNumber" + 1, "UpdatedAt" = {now}
            RETURNING "LastNumber" AS "Value"
            """).ToListAsync(ct);
        return rows.Single();
    }

    private async Task<(Company Company, CompanySettings Settings)> CompanyAndSettingsAsync(CancellationToken ct)
    {
        var company = await db.Set<Company>().FirstAsync(c => c.Id == context.TenantId, ct);
        var settings = await db.Set<CompanySettings>().FirstOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = CompanyDefaults.Settings(company);
            db.Add(settings);
            await db.SaveChangesAsync(ct);
        }
        return (company, settings);
    }

    private static NumberingRule RuleOrDefault(Dictionary<string, NumberingRule> rules, DocumentTypeDefinition type) =>
        rules.GetValueOrDefault(type.Key) ?? new NumberingRule
        {
            DocumentType = type.Key,
            Prefix = type.DefaultPrefix,
            IncludeBranchCode = type.IncludeBranchCode,
            IncludeFinancialYear = type.IncludeFinancialYear,
        };

    private static NumberingRuleResponse ToResponse(NumberingRule r, CompanySettings s, string branchCode, string year) => new(
        r.DocumentType, r.Prefix, r.Padding, r.IncludeBranchCode, r.IncludeFinancialYear, s.FinancialYearStartMonth, year, branchCode,
        NumberFormat.Format(r.Prefix, r.IncludeBranchCode ? branchCode : null, r.IncludeFinancialYear ? year : null, 1, r.Padding));
}
