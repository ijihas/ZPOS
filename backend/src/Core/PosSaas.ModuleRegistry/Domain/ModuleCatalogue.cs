// Seed data for the module catalogue (spec 1, 5.12, 7). Inventory & Accounts is always on for every company; Laundry is
// the first sales app; the rest are "Coming soon" stubs. Which apps a company may enable is decided by its plan
// (Plan.AllowedModuleKeys), not here.

namespace PosSaas.ModuleRegistry.Domain;

public static class ModuleCatalogue
{
    public const string InventoryAccounts = "inventory-accounts";
    public const string Laundry = "laundry";
    public const string RetailPos = "retail-pos";
    public const string Restaurant = "restaurant";
    public const string Waiter = "waiter";
    public const string Gym = "gym";
    public const string VanSales = "van-sales";
    public const string Crm = "crm";

    /// <summary>Apps enabled automatically when a company is created.</summary>
    public static IReadOnlyList<string> AlwaysOnKeys => All.Where(d => d.IsAlwaysOn).Select(d => d.Key).ToList();

    public static IReadOnlyList<ModuleDefinition> All { get; } =
    [
        Define(1, InventoryAccounts, "Inventory & Accounts", "boxes", "#2563EB", alwaysOn: true),
        Define(2, Laundry, "Laundry Management", "shirt", "#0891B2", requires: [InventoryAccounts]),
        Define(3, RetailPos, "Retail POS", "shopping-cart", "#16A34A", requires: [InventoryAccounts], comingSoon: true),
        Define(4, Restaurant, "Restaurant POS", "utensils", "#EA580C", requires: [InventoryAccounts], comingSoon: true),
        Define(5, Waiter, "Waiter Ordering App", "concierge-bell", "#DB2777", requires: [Restaurant], comingSoon: true),
        Define(6, Gym, "Gym Management", "dumbbell", "#7C3AED", requires: [InventoryAccounts], comingSoon: true),
        Define(7, VanSales, "Van Sales App", "truck", "#059669", requires: [InventoryAccounts], comingSoon: true),
        Define(8, Crm, "CRM", "users", "#4F46E5", comingSoon: true),
    ];

    private static ModuleDefinition Define(
        int order, string key, string name, string icon, string color,
        string[]? requires = null, bool comingSoon = false, bool alwaysOn = false) => new()
    {
        Key = key,
        Name = name,
        NameKey = $"modules.{key}.name",
        DescriptionKey = $"modules.{key}.description",
        Icon = icon,
        Color = color,
        RequiresKeys = requires ?? [],
        SortOrder = order,
        IsComingSoon = comingSoon,
        IsAlwaysOn = alwaysOn,
    };
}
