// Identity's implementation of the Tenancy membership port, including the roles staged for a new company.
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel.Permissions;
using PosSaas.Tenancy.Application;

namespace PosSaas.Identity.Application;

internal sealed class CompanyMembershipDirectory(AppDbContext db, PermissionCatalog catalog) : ICompanyMembershipDirectory
{
    public async Task<IReadOnlyList<CompanyMembershipInfo>> GetActiveMembershipsAsync(Guid userId, CancellationToken ct = default) =>
        await (from m in db.Set<UserCompanyMembership>()
               join r in db.Set<Role>().IgnoreQueryFilters() on m.RoleId equals r.Id
               where m.UserId == userId && m.IsActive
               select new CompanyMembershipInfo(m.CompanyId, r.Name)).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountActiveUsersAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken ct = default) =>
        await (from m in db.Set<UserCompanyMembership>()
               join u in db.Set<User>() on m.UserId equals u.Id
               where companyIds.Contains(m.CompanyId) && m.IsActive && u.Status == UserStatus.Active
               group m by m.CompanyId into g
               select new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);

    public Task<int> CountActiveUsersOnPlatformAsync(CancellationToken ct = default) =>
        (from m in db.Set<UserCompanyMembership>()
         join u in db.Set<User>() on m.UserId equals u.Id
         where m.IsActive && u.Status == UserStatus.Active
         select m.UserId).Distinct().CountAsync(ct);

    public void StageCompanyAccess(Guid companyId, Guid ownerUserId)
    {
        Role? owner = null;
        foreach (var systemRole in Enum.GetValues<SystemRole>())
        {
            var role = new Role { TenantId = companyId, Name = systemRole.ToString(), SystemRole = systemRole, MaxDiscountPercent = Role.DefaultMaxDiscount(systemRole) };
            db.Add(role);
            db.AddRange(catalog.DefaultsFor(systemRole).Select(p => new RolePermission { TenantId = companyId, RoleId = role.Id, Permission = p }));
            if (systemRole == SystemRole.Owner) owner = role;
        }

        db.Add(new UserCompanyMembership { UserId = ownerUserId, CompanyId = companyId, RoleId = owner!.Id, AllBranches = true });
    }
}
