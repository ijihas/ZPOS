// Pure enable/disable rules: coming-soon gate, plan gate (allowed apps), required modules, always-on apps and dependents
// that block disabling.
using PosSaas.SharedKernel;

namespace PosSaas.ModuleRegistry.Domain;

public static class ModuleRules
{
    /// <param name="planAllowedKeys">Apps the company's plan allows; null when the company has no subscription (no plan gate).</param>
    public static Result CanEnable(
        ModuleDefinition module, IReadOnlyCollection<string>? planAllowedKeys, IReadOnlySet<string> activeKeys, IReadOnlyCollection<ModuleDefinition> catalogue)
    {
        if (module.IsComingSoon)
        {
            return Error.Conflict("module.coming_soon", $"{module.Name} is coming soon", Args(module));
        }

        if (!module.IsAlwaysOn && planAllowedKeys is not null && !planAllowedKeys.Contains(module.Key))
        {
            return Error.Conflict("module.not_in_plan", $"{module.Name} is not included in your plan", Args(module));
        }

        var missing = module.RequiresKeys.Where(k => !activeKeys.Contains(k)).Select(k => NameOf(k, catalogue)).ToList();
        return missing.Count == 0
            ? Result.Success()
            : Error.Conflict("module.requires", $"Requires {string.Join(", ", missing)}",
                new Dictionary<string, object?> { ["module"] = module.Key, ["requires"] = module.RequiresKeys.Where(k => !activeKeys.Contains(k)).ToArray() });
    }

    public static Result CanDisable(string moduleKey, IReadOnlySet<string> activeKeys, IReadOnlyCollection<ModuleDefinition> catalogue)
    {
        if (catalogue.FirstOrDefault(d => d.Key == moduleKey) is { IsAlwaysOn: true } alwaysOn)
        {
            return Error.Conflict("module.always_on", $"{alwaysOn.Name} is always on and cannot be disabled", Args(alwaysOn));
        }

        var dependents = catalogue.Where(d => activeKeys.Contains(d.Key) && d.RequiresKeys.Contains(moduleKey)).ToList();

        return dependents.Count == 0
            ? Result.Success()
            : Error.Conflict("module.required_by", $"Required by {string.Join(", ", dependents.Select(d => d.Name))}",
                new Dictionary<string, object?> { ["module"] = moduleKey, ["requiredBy"] = dependents.Select(d => d.Key).ToArray() });
    }

    private static Dictionary<string, object?> Args(ModuleDefinition module) => new() { ["module"] = module.Key };

    private static string NameOf(string key, IReadOnlyCollection<ModuleDefinition> catalogue) =>
        catalogue.FirstOrDefault(d => d.Key == key)?.Name ?? key;
}
