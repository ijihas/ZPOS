// Lists the catalogue with the current company's status and enables/disables modules.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tenancy.Application;

namespace PosSaas.ModuleRegistry.Application;

public sealed record ModuleResponse(
    string Key,
    string Name,
    string NameKey,
    string DescriptionKey,
    string Icon,
    string Color,
    string[] RequiresKeys,
    bool IsComingSoon,
    bool IsAlwaysOn,
    bool IncludedInPlan,
    ModuleStatus Status,
    DateTime? EnabledAt);

public sealed class ModuleService(AppDbContext db, ITenantContext context, ICompanySubscriptions subscriptions, IAuditLog audit)
{
    public static readonly Error NotFound = Error.NotFound("module.not_found", "Unknown module.");

    public async Task<List<ModuleResponse>> ListAsync(CancellationToken ct)
    {
        var catalogue = await db.Set<ModuleDefinition>().OrderBy(d => d.SortOrder).ToListAsync(ct);
        var states = await db.Set<CompanyModule>().ToDictionaryAsync(m => m.ModuleKey, ct);
        var allowed = (await subscriptions.GetLimitsAsync(context.TenantId, ct))?.AllowedModuleKeys;

        return catalogue.Select(d =>
        {
            var state = states.GetValueOrDefault(d.Key);
            return new ModuleResponse(d.Key, d.Name, d.NameKey, d.DescriptionKey, d.Icon, d.Color, d.RequiresKeys,
                d.IsComingSoon, d.IsAlwaysOn, d.IsAlwaysOn || (allowed?.Contains(d.Key) ?? true), state?.Status ?? ModuleStatus.NotEnabled, state?.EnabledAt);
        }).ToList();
    }

    /// <summary>The catalogue without a company (the launcher before the first company exists): every app not enabled.</summary>
    public async Task<List<ModuleResponse>> CatalogueAsync(CancellationToken ct) =>
        (await db.Set<ModuleDefinition>().OrderBy(d => d.SortOrder).ToListAsync(ct))
            .Select(d => new ModuleResponse(d.Key, d.Name, d.NameKey, d.DescriptionKey, d.Icon, d.Color, d.RequiresKeys,
                d.IsComingSoon, d.IsAlwaysOn, d.IsAlwaysOn, ModuleStatus.NotEnabled, null))
            .ToList();

    public async Task<Result> EnableAsync(string key, CancellationToken ct)
    {
        var catalogue = await db.Set<ModuleDefinition>().ToListAsync(ct);
        var module = catalogue.FirstOrDefault(d => d.Key == key);
        if (module is null) return Result.Failure(NotFound);

        var states = await db.Set<CompanyModule>().ToListAsync(ct);
        var state = states.FirstOrDefault(s => s.ModuleKey == key);
        if (state?.Status == ModuleStatus.Active) return Result.Success();

        var allowed = (await subscriptions.GetLimitsAsync(context.TenantId, ct))?.AllowedModuleKeys;
        var check = ModuleRules.CanEnable(module, allowed, ActiveKeys(states), catalogue);
        if (check.IsFailure) return check;

        if (state is null)
        {
            state = new CompanyModule { ModuleKey = key };
            db.Add(state);
        }
        state.Status = ModuleStatus.Active;
        state.EnabledAt = DateTime.UtcNow;
        state.EnabledByUserId = context.UserId;
        audit.Record(AuditActions.ModuleEnabled, nameof(CompanyModule), state.Id, new { module = key });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> DisableAsync(string key, CancellationToken ct)
    {
        var catalogue = await db.Set<ModuleDefinition>().ToListAsync(ct);
        if (catalogue.All(d => d.Key != key)) return Result.Failure(NotFound);

        var states = await db.Set<CompanyModule>().ToListAsync(ct);
        var state = states.FirstOrDefault(s => s.ModuleKey == key);
        if (state is null || state.Status != ModuleStatus.Active) return Result.Success();

        var check = ModuleRules.CanDisable(key, ActiveKeys(states), catalogue);
        if (check.IsFailure) return check;

        state.Status = ModuleStatus.Disabled;
        audit.Record(AuditActions.ModuleDisabled, nameof(CompanyModule), state.Id, new { module = key });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static HashSet<string> ActiveKeys(IEnumerable<CompanyModule> states) =>
        states.Where(s => s.Status == ModuleStatus.Active).Select(s => s.ModuleKey).ToHashSet();
}
