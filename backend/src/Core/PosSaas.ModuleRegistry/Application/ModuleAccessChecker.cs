// Backs ModuleInstalledFilter: is the module Active for the current company?
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Modules;

namespace PosSaas.ModuleRegistry.Application;

internal sealed class ModuleAccessChecker(AppDbContext db, ITenantContext context) : IModuleAccessChecker
{
    // TODO: cache per company and invalidate on enable/disable.
    public Task<bool> IsActiveAsync(string moduleKey, CancellationToken cancellationToken = default) =>
        context.HasCompany
            ? db.Set<CompanyModule>().AnyAsync(m => m.ModuleKey == moduleKey && m.Status == ModuleStatus.Active, cancellationToken)
            : Task.FromResult(false);
}
