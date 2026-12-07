// An installable application in the platform catalogue (global, seeded; not company-scoped).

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

    /// <summary>Listed in the launcher but not built yet; cannot be enabled (spec 7).</summary>
    public bool IsComingSoon { get; set; }

    /// <summary>Enabled for every company at creation and cannot be disabled (spec 5.12: Inventory & Accounts).</summary>
    public bool IsAlwaysOn { get; set; }

    public int SortOrder { get; set; }
}
