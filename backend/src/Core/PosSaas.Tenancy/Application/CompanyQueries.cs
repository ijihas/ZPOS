// Read side for /api/companies/mine: the user's companies with role, app/user counts and subscription.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed class CompanyQueries(
    AppDbContext db,
    ICompanyMembershipDirectory memberships,
    ICompanyAppStats appStats,
    ICompanySubscriptions subscriptions)
{
    public async Task<List<MyCompanyResponse>> GetMineAsync(Guid userId, CancellationToken ct)
    {
        var mine = await memberships.GetActiveMembershipsAsync(userId, ct);
        var ids = mine.Select(m => m.CompanyId).ToList();

        var companies = await db.Set<Company>().Where(c => ids.Contains(c.Id)).OrderBy(c => c.Name).ToListAsync(ct);
        var apps = await appStats.GetActiveModuleKeysAsync(ids, ct);
        var users = await memberships.CountActiveUsersAsync(ids, ct);
        var subs = await subscriptions.GetSummariesAsync(ids, ct);
        var roles = mine.ToDictionary(m => m.CompanyId, m => m.RoleName);

        return companies.Select(c => new MyCompanyResponse(
            c.Id, c.Name, c.Code, c.Industry, c.Country, c.Currency, c.Timezone, c.TaxMode, c.TaxRegistrationNo, c.Address, c.Status, c.LogoUrl,
            c.DefaultLanguage, roles[c.Id], apps.GetValueOrDefault(c.Id)?.Length ?? 0, users.GetValueOrDefault(c.Id),
            subs.GetValueOrDefault(c.Id))).ToList();
    }
}
