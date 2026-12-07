// Seed data for the module catalogue. Laundry is the MVP module; the rest are "Coming soon" stubs (spec 1, 7).
// MinimumPlan values are placeholders until the Plan entity replaces them (Phase 1).
using PosSaas.Tenancy.Domain;

namespace PosSaas.ModuleRegistry.Domain;

public static class ModuleCatalogue
{
    public const string Supermarket = "supermarket";
    public const string Restaurant = "restaurant";
    public const string Laundry = "laundry";
    public const string Gym = "gym";
    public const string Waiter = "waiter";
    public const string VanSales = "van-sales";
    public const string Crm = "crm";

    public static IReadOnlyList<ModuleDefinition> All { get; } =
    [
        Define(1, Supermarket, "Supermarket POS", "shopping-cart", "#2563EB", comingSoon: true),
        Define(2, Restaurant, "Restaurant POS", "utensils", "#EA580C", comingSoon: true),
        Define(3, Laundry, "Laundry Management", "shirt", "#0891B2"),
        Define(4, Gym, "Gym Management", "dumbbell", "#7C3AED", comingSoon: true),
        Define(5, Waiter, "Waiter Ordering App", "concierge-bell", "#DB2777", requires: [Restaurant], comingSoon: true),
        Define(6, VanSales, "Van Sales App", "truck", "#059669", comingSoon: true),
        Define(7, Crm, "CRM", "users", "#4F46E5", comingSoon: true),
    ];

    private static ModuleDefinition Define(
        int order, string key, string name, string icon, string color,
        string[]? requires = null, SubscriptionPlan minimumPlan = SubscriptionPlan.Free, bool comingSoon = false) => new()
    {
        Key = key,
        Name = name,
        NameKey = $"modules.{key}.name",
        DescriptionKey = $"modules.{key}.description",
        Icon = icon,
        Color = color,
        RequiresKeys = requires ?? [],
        MinimumPlan = minimumPlan,
        SortOrder = order,
        IsComingSoon = comingSoon,
    };
}
