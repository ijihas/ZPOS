// Identity's implementation of the Tenancy membership port.
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Application;

namespace PosSaas.Identity.Application;

internal sealed class CompanyMembershipDirectory(AppDbContext db) : ICompanyMembershipDirectory
{
    public async Task<IReadOnlyList<CompanyMembershipInfo>> GetActiveMembershipsAsync(Guid userId, CancellationToken ct = default) =>
        await (from m in db.Set<UserCompanyMembership>()
               join r in db.Set<Role>().IgnoreQueryFilters() on m.RoleId equals r.Id
               where m.UserId == userId && m.IsActive
               select new CompanyMembershipInfo(m.CompanyId, r.Name)).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, int>> CountActiveUsersAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken ct = default) =>
        await db.Set<UserCompanyMembership>()
            .Where(m => companyIds.Contains(m.CompanyId) && m.IsActive)
            .GroupBy(m => m.CompanyId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), ct);

    public void AddOwner(Guid companyId, Guid userId)
    {
        var owner = new Role { TenantId = companyId, Name = Role.OwnerName, IsSystem = true };
        db.AddRange(
            owner,
            new RolePermission { TenantId = companyId, RoleId = owner.Id, Permission = RolePermission.All },
            new UserCompanyMembership { UserId = userId, CompanyId = companyId, RoleId = owner.Id });
    }
}
