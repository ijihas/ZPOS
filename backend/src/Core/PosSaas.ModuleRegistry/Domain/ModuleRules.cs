// Pure enable/disable rules: coming-soon gate, plan gate, required modules, and dependents that block disabling.
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Domain;

namespace PosSaas.ModuleRegistry.Domain;

public static class ModuleRules
{
    public static Result CanEnable(
        ModuleDefinition module, SubscriptionPlan companyPlan, IReadOnlySet<string> activeKeys, IReadOnlyCollection<ModuleDefinition> catalogue)
    {
        if (module.IsComingSoon)
        {
            return Result.Failure(new Error("module.coming_soon", $"{module.Name} is coming soon"));
        }

        if (companyPlan < module.MinimumPlan)
        {
            return Result.Failure(new Error("module.plan_required", $"Requires the {module.MinimumPlan} plan or higher"));
        }

        var missing = module.RequiresKeys.Where(k => !activeKeys.Contains(k)).Select(k => NameOf(k, catalogue)).ToList();
        return missing.Count == 0
            ? Result.Success()
            : Result.Failure(new Error("module.requires", $"Requires {string.Join(", ", missing)}"));
    }

    public static Result CanDisable(string moduleKey, IReadOnlySet<string> activeKeys, IReadOnlyCollection<ModuleDefinition> catalogue)
    {
        var dependents = catalogue
            .Where(d => activeKeys.Contains(d.Key) && d.RequiresKeys.Contains(moduleKey))
            .Select(d => d.Name)
            .ToList();

        return dependents.Count == 0
            ? Result.Success()
            : Result.Failure(new Error("module.required_by", $"Required by {string.Join(", ", dependents)}"));
    }

    private static string NameOf(string key, IReadOnlyCollection<ModuleDefinition> catalogue) =>
        catalogue.FirstOrDefault(d => d.Key == key)?.Name ?? key;
}
