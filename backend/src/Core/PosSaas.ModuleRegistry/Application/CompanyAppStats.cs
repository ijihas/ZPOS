// ModuleRegistry's implementations of the Tenancy ports: active apps per company, and staging the default apps for a new company.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.Tenancy.Application;

namespace PosSaas.ModuleRegistry.Application;

internal sealed class CompanyAppStats(AppDbContext db, TimeProvider clock) : ICompanyAppStats, ICompanyModuleActivator
{
    public async Task<IReadOnlyDictionary<Guid, string[]>> GetActiveModuleKeysAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default)
    {
        var rows = await db.Set<CompanyModule>()
            .IgnoreQueryFilters()
            .Where(m => companyIds.Contains(m.TenantId) && !m.IsDeleted && m.Status == ModuleStatus.Active)
            .Select(m => new { m.TenantId, m.ModuleKey })
            .ToListAsync(cancellationToken);
        return rows.GroupBy(r => r.TenantId).ToDictionary(g => g.Key, g => g.Select(r => r.ModuleKey).Order().ToArray());
    }

    public void StageDefaultApps(Guid companyId)
    {
        foreach (var key in ModuleCatalogue.AlwaysOnKeys)
        {
            db.Add(new CompanyModule
            {
                TenantId = companyId,
                ModuleKey = key,
                Status = ModuleStatus.Active,
                EnabledAt = clock.GetUtcNow().UtcDateTime,
            });
        }
    }
}
