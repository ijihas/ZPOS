// Membership checks used by tenant resolution and company selection.
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Identity.Application;

public sealed class CompanyAccessService(AppDbContext db)
{
    /// <summary>True when the user is an active member of an active company.</summary>
    public Task<bool> IsActiveMemberAsync(Guid userId, Guid companyId, CancellationToken ct = default) =>
        ActiveMembership(userId, companyId).AnyAsync(ct);

    /// <summary>Permission keys of the user's role in the company, or null when not an active member.</summary>
    public async Task<IReadOnlyList<string>?> GetPermissionsAsync(Guid userId, Guid companyId, CancellationToken ct = default)
    {
        var membership = await ActiveMembership(userId, companyId).FirstOrDefaultAsync(ct);
        if (membership is null) return null;

        // The company is not selected yet, so the company filter must be bypassed explicitly.
        return await db.Set<RolePermission>()
            .IgnoreQueryFilters()
            .Where(p => p.TenantId == companyId && p.RoleId == membership.RoleId)
            .Select(p => p.Permission)
            .ToListAsync(ct);
    }

    // TODO: cache per (user, company) for a short time; this runs on every company-scoped request.
    private IQueryable<UserCompanyMembership> ActiveMembership(Guid userId, Guid companyId) =>
        from m in db.Set<UserCompanyMembership>()
        join c in db.Set<Company>() on m.CompanyId equals c.Id
        join u in db.Set<User>() on m.UserId equals u.Id
        where m.UserId == userId && m.CompanyId == companyId && m.IsActive
              && c.Status == CompanyStatus.Active && u.IsActive
        select m;
}
