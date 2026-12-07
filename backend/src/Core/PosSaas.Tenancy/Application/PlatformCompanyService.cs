// Platform super-admin (spec 4.5): list/search companies across tenants, suspend/reactivate, platform stats.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record AdminCompanyResponse(
    Guid Id,
    string Name,
    string Code,
    BusinessType BusinessType,
    string Country,
    CompanyStatus Status,
    string? SuspensionReason,
    DateTime CreatedAt,
    int BranchCount,
    int ActiveUserCount,
    string[] ActiveModules,
    SubscriptionSummary? Subscription);

public sealed record AdminCompanyPage(IReadOnlyList<AdminCompanyResponse> Items, int Total, int Page, int PageSize);

public sealed record SuspendCompanyRequest(string Reason);

public sealed record PlatformStatsResponse(int Companies, int ActiveCompanies, int SuspendedCompanies, int ActiveUsers, int OrdersToday);

public sealed class PlatformCompanyService(
    AppDbContext db,
    ICompanyMembershipDirectory memberships,
    ICompanyAppStats appStats,
    ICompanySubscriptions subscriptions,
    IAuditLog audit)
{
    public static readonly Error NotFound = Error.NotFound("company.not_found", "Company not found.");

    public async Task<AdminCompanyPage> ListAsync(string? search, CompanyStatus? status, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Set<Company>().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(c => EF.Functions.ILike(c.Name, term) || EF.Functions.ILike(c.Code, term));
        }
        if (status is { } s) query = query.Where(c => c.Status == s);

        var total = await query.CountAsync(ct);
        var companies = await query.OrderBy(c => c.Name).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new AdminCompanyPage(await DescribeAsync(companies, ct), total, page, pageSize);
    }

    public async Task<Result<AdminCompanyResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await db.Set<Company>().FirstOrDefaultAsync(c => c.Id == id, ct) is { } company
            ? (await DescribeAsync([company], ct))[0]
            : NotFound;

    public async Task<Result<AdminCompanyResponse>> SuspendAsync(Guid id, SuspendCompanyRequest request, CancellationToken ct)
    {
        if (new ValidationErrors().AddIf(string.IsNullOrWhiteSpace(request.Reason), "reason", "validation.required").ToError() is { } invalid)
            return invalid;
        return await SetStatusAsync(id, CompanyStatus.Suspended, request.Reason.Trim(), AuditActions.CompanySuspended, ct);
    }

    public Task<Result<AdminCompanyResponse>> ReactivateAsync(Guid id, CancellationToken ct) =>
        SetStatusAsync(id, CompanyStatus.Active, null, AuditActions.CompanyReactivated, ct);

    public async Task<PlatformStatsResponse> StatsAsync(CancellationToken ct)
    {
        var byStatus = await db.Set<Company>().GroupBy(c => c.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        int Count(CompanyStatus s) => byStatus.FirstOrDefault(x => x.Key == s)?.Count ?? 0;

        // OrdersToday is a stub until laundry orders exist (Phase 5); see GAP_REPORT.
        return new PlatformStatsResponse(
            byStatus.Sum(x => x.Count), Count(CompanyStatus.Active), Count(CompanyStatus.Suspended),
            await memberships.CountActiveUsersOnPlatformAsync(ct), OrdersToday: 0);
    }

    private async Task<Result<AdminCompanyResponse>> SetStatusAsync(
        Guid id, CompanyStatus status, string? reason, string auditAction, CancellationToken ct)
    {
        if (await db.Set<Company>().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } company) return NotFound;
        if (company.Status == status) return (await DescribeAsync([company], ct))[0];

        company.Status = status;
        company.SuspensionReason = reason;
        audit.Record(auditAction, nameof(Company), company.Id, new { reason }, companyId: company.Id);
        await db.SaveChangesAsync(ct);
        return (await DescribeAsync([company], ct))[0];
    }

    private async Task<List<AdminCompanyResponse>> DescribeAsync(IReadOnlyList<Company> companies, CancellationToken ct)
    {
        var ids = companies.Select(c => c.Id).ToList();
        var branches = await db.Set<Branch>().IgnoreQueryFilters()
            .Where(b => ids.Contains(b.TenantId) && !b.IsDeleted)
            .GroupBy(b => b.TenantId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var users = await memberships.CountActiveUsersAsync(ids, ct);
        var apps = await appStats.GetActiveModuleKeysAsync(ids, ct);
        var subs = await subscriptions.GetSummariesAsync(ids, ct);

        return companies.Select(c => new AdminCompanyResponse(
            c.Id, c.Name, c.Code, c.BusinessType, c.Country, c.Status, c.SuspensionReason, c.CreatedAt,
            branches.GetValueOrDefault(c.Id), users.GetValueOrDefault(c.Id), apps.GetValueOrDefault(c.Id) ?? [],
            subs.GetValueOrDefault(c.Id))).ToList();
    }
}
