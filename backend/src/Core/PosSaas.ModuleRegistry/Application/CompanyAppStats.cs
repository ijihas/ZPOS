// ModuleRegistry's implementations of the Tenancy ports: active apps per company, and staging an app for a new company.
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

    public void StageActivation(Guid companyId, string moduleKey)
    {
        if (ModuleCatalogue.All.FirstOrDefault(d => d.Key == moduleKey) is not { IsComingSoon: false })
            throw new InvalidOperationException($"Module '{moduleKey}' cannot be enabled for a new company.");

        db.Add(new CompanyModule
        {
            TenantId = companyId,
            ModuleKey = moduleKey,
            Status = ModuleStatus.Active,
            EnabledAt = clock.GetUtcNow().UtcDateTime,
        });
    }
}
