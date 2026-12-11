using Microsoft.EntityFrameworkCore;
using PosSaas.Accounting.Application;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Taxes.Domain;

namespace PosSaas.Taxes.Application;

public sealed class TaxMasterService(
    AppDbContext db,
    ITenantContext tenantContext,
    ITaxCalculationEngine calculationEngine,
    ILedgerAccountLookup ledgerAccounts) : ITaxMasterService
{
    private static readonly (string Code, string Name, string Description)[] InitialCategories =
    [
        ("B2B", "Business to Business", "Business-to-business supplies."),
        ("B2C", "Business to Consumer", "Business-to-consumer supplies."),
        ("EXPORT", "Export", "Zero-rated export supplies."),
        ("NON_TAXABLE", "Non-Taxable", "Out-of-scope supplies."),
        ("REVERSE_CHARGE", "Reverse Charge", "Self-assessed tax treatment."),
    ];

    public async Task<IReadOnlyList<TaxMasterResponse>> GetAllAsync(
        DateOnly? asOf, bool includeInactive, CancellationToken ct)
    {
        var date = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var query = db.Set<TaxMaster>().AsNoTracking()
            .Include(item => item.CategoryMappings)
            .Include(item => item.RateVersions).ThenInclude(item => item.CalculationRows)
            .AsQueryable();
        if (!includeInactive) query = query.Where(item => item.IsActive);
        var taxes = await query.OrderBy(item => item.CountryCode).ThenBy(item => item.Name).ToListAsync(ct);
        return taxes.Select(item => ToResponse(item, ResolveVersion(item.RateVersions, date))).ToArray();
    }

    public async Task<TaxMasterResponse?> GetByIdAsync(Guid id, DateOnly? asOf, CancellationToken ct)
    {
        var tax = await db.Set<TaxMaster>().AsNoTracking()
            .Include(item => item.CategoryMappings)
            .Include(item => item.RateVersions).ThenInclude(item => item.CalculationRows)
            .FirstOrDefaultAsync(item => item.Id == id, ct);
        if (tax is null) return null;
        var date = asOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        return ToResponse(tax, ResolveVersion(tax.RateVersions, date));
    }

    public async Task<IReadOnlyList<TaxRateVersionResponse>?> GetVersionsAsync(Guid id, CancellationToken ct)
    {
        var taxExists = await db.Set<TaxMaster>().AnyAsync(item => item.Id == id, ct);
        if (!taxExists) return null;
        var versions = await db.Set<TaxRateVersion>().AsNoTracking()
            .Include(item => item.CalculationRows)
            .Where(item => item.TaxMasterId == id)
            .OrderByDescending(item => item.EffectiveFrom)
            .ToListAsync(ct);
        return versions.Select(ToResponse).ToArray();
    }

    public async Task<TaxMasterResponse> CreateAsync(CreateTaxMasterRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var country = request.CountryCode.Trim().ToUpperInvariant();
        if (await db.Set<TaxMaster>().AnyAsync(item => item.CountryCode == country && item.Code == code, ct))
            throw new TaxMasterConflictException($"Tax code '{code}' already exists for {country}.");
        await ValidateCategoriesAsync(request.CategoryIds, ct);
        await ValidateLedgerAccountsAsync(request.CalculationRows, ct);

        var tax = new TaxMaster
        {
            Code = code,
            Name = request.Name.Trim(),
            CountryCode = country,
            Type = request.Type,
            IsActive = request.IsActive,
        };
        var version = CreateVersion(tax, request.Rate, request.EffectiveFrom, request.EffectiveTo,
            request.IsInclusive, request.CalculationRows);
        db.Add(tax);
        db.Add(version);
        foreach (var categoryId in request.CategoryIds.Distinct())
            tax.CategoryMappings.Add(new TaxCategoryMapping { TaxCategoryId = categoryId });
        await SaveChangesAsync("Tax code or rate version conflicts with existing data.", ct);
        return ToResponse(tax, version);
    }

    public async Task<TaxMasterResponse?> UpdateAsync(Guid id, UpdateTaxMasterRequest request, CancellationToken ct)
    {
        var tax = await db.Set<TaxMaster>()
            .Include(item => item.CategoryMappings)
            .Include(item => item.RateVersions).ThenInclude(item => item.CalculationRows)
            .FirstOrDefaultAsync(item => item.Id == id, ct);
        if (tax is null) return null;

        var code = request.Code.Trim().ToUpperInvariant();
        var country = request.CountryCode.Trim().ToUpperInvariant();
        if (await db.Set<TaxMaster>().AnyAsync(item => item.Id != id
                && item.CountryCode == country && item.Code == code, ct))
            throw new TaxMasterConflictException($"Tax code '{code}' already exists for {country}.");
        await ValidateCategoriesAsync(request.CategoryIds, ct);
        await ValidateLedgerAccountsAsync(request.CalculationRows, ct);

        tax.Code = code;
        tax.Name = request.Name.Trim();
        tax.CountryCode = country;
        tax.Type = request.Type;
        tax.IsActive = request.IsActive;

        var existingVersion = tax.RateVersions.FirstOrDefault(item => item.EffectiveFrom == request.EffectiveFrom);
        TaxRateVersion rateVersion;
        if (existingVersion is not null)
        {
            if (existingVersion.Rate != request.Rate
                || existingVersion.IsInclusive != request.IsInclusive
                || !RowsMatch(existingVersion.CalculationRows, request.CalculationRows))
                throw new TaxMasterConflictException("A rate and its calculation rows are immutable for an existing effective date. Add a new effective-dated version.");
            EnsureNoOverlap(tax.RateVersions, request.EffectiveFrom, request.EffectiveTo, existingVersion.Id);
            existingVersion.EffectiveTo = request.EffectiveTo;
            rateVersion = existingVersion;
        }
        else
        {
            ClosePreviousVersion(tax.RateVersions, request.EffectiveFrom);
            EnsureNoOverlap(tax.RateVersions, request.EffectiveFrom, request.EffectiveTo);
            rateVersion = CreateVersion(tax, request.Rate, request.EffectiveFrom, request.EffectiveTo,
                request.IsInclusive, request.CalculationRows);
            db.Add(rateVersion);
        }

        var selectedCategoryIds = request.CategoryIds.Distinct().ToHashSet();
        foreach (var mapping in tax.CategoryMappings.Where(item => !selectedCategoryIds.Contains(item.TaxCategoryId)).ToArray())
            db.Remove(mapping);
        var currentCategoryIds = tax.CategoryMappings.Select(item => item.TaxCategoryId).ToHashSet();
        foreach (var categoryId in selectedCategoryIds.Where(item => !currentCategoryIds.Contains(item)))
            tax.CategoryMappings.Add(new TaxCategoryMapping { TaxCategoryId = categoryId });

        await SaveChangesAsync("Tax code or rate version conflicts with existing data.", ct);
        return ToResponse(tax, rateVersion);
    }

    public async Task<IReadOnlyList<TaxCategoryResponse>> GetCategoriesAsync(bool includeInactive, CancellationToken ct)
    {
        await EnsureInitialCategoriesAsync(ct);
        var query = db.Set<TaxCategory>().AsNoTracking();
        if (!includeInactive) query = query.Where(item => item.IsActive);
        var categories = await query.OrderBy(item => item.Name).ToListAsync(ct);
        return categories.Select(ToResponse).ToArray();
    }

    public async Task<TaxCategoryResponse> CreateCategoryAsync(CreateTaxCategoryRequest request, CancellationToken ct)
    {
        var category = new TaxCategory
        {
            Code = request.Code.Trim().ToUpperInvariant(),
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
        };
        db.Add(category);
        await SaveChangesAsync("A category with this code already exists.", ct);
        return ToResponse(category);
    }

    public async Task<TaxCategoryResponse?> UpdateCategoryAsync(
        Guid id, UpdateTaxCategoryRequest request, CancellationToken ct)
    {
        var category = await db.Set<TaxCategory>().FirstOrDefaultAsync(item => item.Id == id, ct);
        if (category is null) return null;
        category.Name = request.Name.Trim();
        category.Description = request.Description?.Trim();
        category.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);
        return ToResponse(category);
    }

    public async Task<TaxCalculationResponse?> CalculateAsync(CalculateTaxRequest request, CancellationToken ct)
    {
        var tax = await db.Set<TaxMaster>().AsNoTracking()
            .Include(item => item.RateVersions).ThenInclude(item => item.CalculationRows)
            .FirstOrDefaultAsync(item => item.Id == request.TaxId && item.IsActive, ct);
        if (tax is null) return null;

        var version = ResolveVersion(tax.RateVersions, request.TransactionDate);
        if (version is null)
            throw new TaxMasterValidationException("No active tax-rate version applies on the transaction date.");
        if (version.CalculationRows.Any(item => item.Type == TaxCalculationType.ProfitTax)
            && !request.IsEligibleForMarginScheme)
            throw new TaxMasterValidationException("This tax includes a profit-tax row and requires an eligible margin-scheme transaction.");

        var eligibleMargin = request.IsEligibleForMarginScheme
            ? Math.Max(0m, request.SellingPrice - request.PurchaseCost)
            : 0m;
        var profitAmount = Math.Max(0m, request.SellingPrice - request.PurchaseCost);
        var profitMarginPercentage = request.ProfitMarginBasis switch
        {
            ProfitMarginBasis.ProfitOnCost when request.PurchaseCost > 0m =>
                profitAmount / request.PurchaseCost * 100m,
            ProfitMarginBasis.GrossMarginOnSellingPrice when request.SellingPrice > 0m =>
                profitAmount / request.SellingPrice * 100m,
            _ => 0m,
        };
        var rows = calculationEngine.Calculate(new TaxCalculationInput(
            version.IsInclusive,
            request.NetAmount,
            request.GrossAmount,
            request.ItemQuantity,
            request.FixedAmount,
            eligibleMargin,
            request.CurrencyScale,
            version.CalculationRows.Select(item => new TaxCalculationInputRow(
                item.RowNumber, item.ComponentName, item.Type, item.Percentage, item.CalculationBase)).ToArray()));
        var total = rows.Sum(item => item.TaxAmount);
        return new TaxCalculationResponse(tax.Id, version.Id, request.TransactionDate, total,
            profitAmount, profitMarginPercentage, rows);
    }

    private async Task ValidateCategoriesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var distinct = ids.Distinct().ToArray();
        var activeCount = await db.Set<TaxCategory>().CountAsync(
            item => distinct.Contains(item.Id) && item.IsActive, ct);
        if (distinct.Length == 0 || activeCount != distinct.Length)
            throw new TaxMasterValidationException("Select only active categories belonging to this company.");
    }

    private async Task ValidateLedgerAccountsAsync(
        IReadOnlyCollection<TaxCalculationRowRequest> rows, CancellationToken ct)
    {
        foreach (var row in rows.Where(item => item.LedgerAccountId.HasValue))
        {
            var role = row.Type switch
            {
                TaxCalculationType.InputTax => TaxAccountRole.Input,
                TaxCalculationType.OutputTax => TaxAccountRole.Output,
                _ => TaxAccountRole.Other,
            };
            if (await ledgerAccounts.GetActiveTaxAccountAsync(row.LedgerAccountId!.Value, role, ct) is null)
                throw new TaxMasterValidationException(
                    $"The selected ledger account for row {row.RowNumber} is inactive, unavailable, or has an invalid classification.");
        }
    }

    private async Task EnsureInitialCategoriesAsync(CancellationToken ct)
    {
        foreach (var (code, name, description) in InitialCategories)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "taxes"."tax_categories"
                    ("Id", "TenantId", "CreatedAt", "IsDeleted", "Code", "Name", "Description", "IsActive")
                VALUES
                    ({Guid.CreateVersion7()}, {tenantContext.TenantId}, {DateTime.UtcNow}, false, {code}, {name}, {description}, true)
                ON CONFLICT ("TenantId", "Code") WHERE "IsDeleted" = false DO NOTHING
                """, ct);
        }
    }

    private async Task SaveChangesAsync(string conflictMessage, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception.InnerException is Npgsql.PostgresException
        {
            SqlState: Npgsql.PostgresErrorCodes.UniqueViolation,
        })
        {
            throw new TaxMasterConflictException(conflictMessage);
        }
    }

    private static TaxRateVersion CreateVersion(
        TaxMaster tax,
        decimal rate,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        bool isInclusive,
        IReadOnlyCollection<TaxCalculationRowRequest> rows)
    {
        var version = new TaxRateVersion
        {
            TaxMaster = tax,
            Rate = rate,
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            IsInclusive = isInclusive,
        };
        foreach (var row in rows.OrderBy(item => item.RowNumber))
        {
            version.CalculationRows.Add(new TaxCalculationRow
            {
                RowNumber = row.RowNumber,
                ComponentName = row.ComponentName.Trim(),
                Type = row.Type,
                LedgerAccountId = row.LedgerAccountId,
                Percentage = row.Percentage,
                CalculationBase = row.CalculationBase,
            });
        }
        return version;
    }

    private static void ClosePreviousVersion(IEnumerable<TaxRateVersion> versions, DateOnly start)
    {
        var previous = versions.Where(item => item.EffectiveFrom < start
                && (item.EffectiveTo is null || item.EffectiveTo >= start))
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();
        if (previous is not null) previous.EffectiveTo = start.AddDays(-1);
    }

    private static void EnsureNoOverlap(
        IEnumerable<TaxRateVersion> versions, DateOnly start, DateOnly? end, Guid? ignoreId = null)
    {
        var candidateEnd = end ?? DateOnly.MaxValue;
        if (versions.Any(item => item.Id != ignoreId
                && start <= (item.EffectiveTo ?? DateOnly.MaxValue)
                && candidateEnd >= item.EffectiveFrom))
            throw new TaxMasterConflictException("Tax-rate effective dates cannot overlap.");
    }

    private static bool RowsMatch(
        IEnumerable<TaxCalculationRow> existing,
        IEnumerable<TaxCalculationRowRequest> requested)
    {
        var current = existing.OrderBy(item => item.RowNumber).ToArray();
        var next = requested.OrderBy(item => item.RowNumber).ToArray();
        return current.Length == next.Length && current.Zip(next).All(pair =>
            pair.First.RowNumber == pair.Second.RowNumber
            && pair.First.ComponentName == pair.Second.ComponentName.Trim()
            && pair.First.Type == pair.Second.Type
            && pair.First.LedgerAccountId == pair.Second.LedgerAccountId
            && pair.First.Percentage == pair.Second.Percentage
            && pair.First.CalculationBase == pair.Second.CalculationBase);
    }

    private static TaxRateVersion? ResolveVersion(IEnumerable<TaxRateVersion> versions, DateOnly date) =>
        versions.Where(item => item.EffectiveFrom <= date && (item.EffectiveTo is null || item.EffectiveTo >= date))
            .OrderByDescending(item => item.EffectiveFrom)
            .FirstOrDefault();

    private static TaxMasterResponse ToResponse(TaxMaster tax, TaxRateVersion? version) =>
        new(tax.Id, tax.Code, tax.Name, tax.CountryCode, tax.Type, tax.IsActive,
            tax.CategoryMappings.Select(item => item.TaxCategoryId).ToArray(),
            version is null ? null : ToResponse(version));

    private static TaxRateVersionResponse ToResponse(TaxRateVersion version) =>
        new(version.Id, version.Rate, version.EffectiveFrom, version.EffectiveTo, version.IsInclusive,
            version.CalculationRows.OrderBy(item => item.RowNumber)
                .Select(item => new TaxCalculationRowResponse(item.Id, item.RowNumber, item.ComponentName,
                    item.Type, item.LedgerAccountId, item.Percentage, item.CalculationBase)).ToArray());

    private static TaxCategoryResponse ToResponse(TaxCategory category) =>
        new(category.Id, category.Code, category.Name, category.Description, category.IsActive);
}
