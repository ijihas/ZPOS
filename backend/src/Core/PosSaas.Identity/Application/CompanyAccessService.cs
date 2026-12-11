// Who may act in which company and branch: used by tenant resolution, company selection, refresh and PIN login.
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Identity.Application;

/// <summary>An active membership of an active user in an active company, with its branch scope.</summary>
public sealed record MembershipAccess(
    Guid MembershipId,
    Guid UserId,
    Guid CompanyId,
    Guid RoleId,
    string RoleName,
    bool IsOwner,
    bool AllBranches,
    IReadOnlyList<Guid> BranchIds,
    decimal MaxDiscountPercent = 0m)
{
    public IReadOnlyList<Guid> TokenBranchIds => AllBranches ? [] : BranchIds;
}

public sealed class CompanyAccessService(AppDbContext db)
{
    // TODO: cache per (user, company) for a short time and invalidate on membership changes; runs on every request.
    public async Task<MembershipAccess?> GetAccessAsync(Guid userId, Guid companyId, CancellationToken ct = default)
    {
        var row = await (from m in db.Set<UserCompanyMembership>()
                         join c in db.Set<Company>() on m.CompanyId equals c.Id
                         join u in db.Set<User>() on m.UserId equals u.Id
                         join r in db.Set<Role>().IgnoreQueryFilters() on m.RoleId equals r.Id
                         where m.UserId == userId && m.CompanyId == companyId && m.IsActive
                               && c.Status == CompanyStatus.Active && u.Status == UserStatus.Active
                         select new { m.Id, m.RoleId, r.Name, r.SystemRole, r.MaxDiscountPercent, m.AllBranches }).FirstOrDefaultAsync(ct);
        if (row is null) return null;

        var branchIds = row.AllBranches
            ? []
            : await (from a in db.Set<UserBranchAccess>().IgnoreQueryFilters()
                     join b in LiveBranches(companyId) on a.BranchId equals b.Id
                     where a.MembershipId == row.Id && !a.IsDeleted
                     select b.Id).ToListAsync(ct);

        var isOwner = row.SystemRole == PosSaas.SharedKernel.Permissions.SystemRole.Owner;
        return new MembershipAccess(row.Id, userId, companyId, row.RoleId, row.Name, isOwner, row.AllBranches, branchIds,
            isOwner ? 100m : row.MaxDiscountPercent);
    }

    public async Task<IReadOnlyList<string>> GetPermissionsAsync(MembershipAccess access, CancellationToken ct = default) =>
        await db.Set<RolePermission>().IgnoreQueryFilters()
            .Where(p => p.TenantId == access.CompanyId && p.RoleId == access.RoleId && !p.IsDeleted)
            .Select(p => p.Permission).OrderBy(p => p).ToListAsync(ct);

    /// <summary>True when the branch is a live, active branch of the company that the membership may use.</summary>
    public async Task<bool> CanUseBranchAsync(MembershipAccess access, Guid branchId, CancellationToken ct = default) =>
        (access.AllBranches || access.BranchIds.Contains(branchId))
        && await LiveBranches(access.CompanyId).AnyAsync(b => b.Id == branchId && b.Status == BranchStatus.Active, ct);

    /// <summary>The head office when accessible, otherwise the first accessible active branch (by code).</summary>
    public async Task<Guid?> DefaultBranchAsync(MembershipAccess access, CancellationToken ct = default)
    {
        var candidates = LiveBranches(access.CompanyId).Where(b => b.Status == BranchStatus.Active);
        if (!access.AllBranches) candidates = candidates.Where(b => access.BranchIds.Contains(b.Id));
        return await candidates.OrderByDescending(b => b.IsHeadOffice).ThenBy(b => b.Code).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
    }

    private IQueryable<Branch> LiveBranches(Guid companyId) =>
        db.Set<Branch>().IgnoreQueryFilters().Where(b => b.TenantId == companyId && !b.IsDeleted);
}
