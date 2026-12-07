// An installable application in the platform catalogue (global, seeded; not company-scoped).
using PosSaas.Tenancy.Domain;

namespace PosSaas.ModuleRegistry.Domain;

public sealed class ModuleDefinition
{
    public string Key { get; set; } = string.Empty;

    /// <summary>English fallback name, used in API error messages; UIs translate NameKey.</summary>
    public string Name { get; set; } = string.Empty;

    public string NameKey { get; set; } = string.Empty;
    public string DescriptionKey { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;

    /// <summary>Keys of modules that must be Active before this one can be enabled.</summary>
    public string[] RequiresKeys { get; set; } = [];

    public SubscriptionPlan MinimumPlan { get; set; } = SubscriptionPlan.Free;

    /// <summary>Listed in the launcher but not built yet; cannot be enabled (spec 4.1: only Laundry in the MVP).</summary>
    public bool IsComingSoon { get; set; }
    public int SortOrder { get; set; }
}
