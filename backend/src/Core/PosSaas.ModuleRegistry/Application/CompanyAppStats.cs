// ModuleRegistry's implementation of the Tenancy app-count port (spans companies, so bypasses the filter).
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.Tenancy.Application;

namespace PosSaas.ModuleRegistry.Application;

internal sealed class CompanyAppStats(AppDbContext db) : ICompanyAppStats
{
    public async Task<IReadOnlyDictionary<Guid, int>> CountActiveAppsAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default) =>
        await db.Set<CompanyModule>()
            .IgnoreQueryFilters()
            .Where(m => companyIds.Contains(m.TenantId) && m.Status == ModuleStatus.Active)
            .GroupBy(m => m.TenantId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);
}
