// Lists the catalogue with the current company's status and enables/disables modules.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Domain;

namespace PosSaas.ModuleRegistry.Application;

public sealed record ModuleResponse(
    string Key,
    string Name,
    string NameKey,
    string DescriptionKey,
    string Icon,
    string Color,
    string[] RequiresKeys,
    SubscriptionPlan MinimumPlan,
    bool IsComingSoon,
    ModuleStatus Status,
    DateTime? EnabledAt);

public sealed class ModuleService(AppDbContext db, ITenantContext context)
{
    public static readonly Error NotFound = new("module.not_found", "Unknown module.");

    public async Task<List<ModuleResponse>> ListAsync(CancellationToken ct)
    {
        var catalogue = await db.Set<ModuleDefinition>().OrderBy(d => d.SortOrder).ToListAsync(ct);
        var states = await db.Set<CompanyModule>().ToDictionaryAsync(m => m.ModuleKey, ct);

        return catalogue.Select(d =>
        {
            var state = states.GetValueOrDefault(d.Key);
            return new ModuleResponse(d.Key, d.Name, d.NameKey, d.DescriptionKey, d.Icon, d.Color, d.RequiresKeys,
                d.MinimumPlan, d.IsComingSoon, state?.Status ?? ModuleStatus.NotEnabled, state?.EnabledAt);
        }).ToList();
    }

    public async Task<Result> EnableAsync(string key, CancellationToken ct)
    {
        var catalogue = await db.Set<ModuleDefinition>().ToListAsync(ct);
        var module = catalogue.FirstOrDefault(d => d.Key == key);
        if (module is null) return Result.Failure(NotFound);

        var states = await db.Set<CompanyModule>().ToListAsync(ct);
        var state = states.FirstOrDefault(s => s.ModuleKey == key);
        if (state?.Status == ModuleStatus.Active) return Result.Success();

        var plan = await db.Set<Company>().Where(c => c.Id == context.TenantId).Select(c => c.Plan).FirstAsync(ct);
        var check = ModuleRules.CanEnable(module, plan, ActiveKeys(states), catalogue);
        if (check.IsFailure) return check;

        if (state is null)
        {
            state = new CompanyModule { ModuleKey = key };
            db.Add(state);
        }
        state.Status = ModuleStatus.Active;
        state.EnabledAt = DateTime.UtcNow;
        state.EnabledByUserId = context.UserId;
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
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static HashSet<string> ActiveKeys(IEnumerable<CompanyModule> states) =>
        states.Where(s => s.Status == ModuleStatus.Active).Select(s => s.ModuleKey).ToHashSet();
}
