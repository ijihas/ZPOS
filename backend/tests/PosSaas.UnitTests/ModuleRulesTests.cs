// Enable/disable rules of the module registry: always-on apps, coming-soon gate, dependencies and plan gates.
using PosSaas.ModuleRegistry.Domain;

namespace PosSaas.UnitTests;

public class ModuleRulesTests
{
    private static readonly IReadOnlyList<ModuleDefinition> Catalogue = ModuleCatalogue.All;
    private static readonly HashSet<string> NoneActive = [];

    // Null = no subscription, so no plan gate.
    private static readonly IReadOnlyCollection<string>? AnyPlan = null;

    // Dependency rules are tested on a buildable pair; the real Restaurant/Waiter are "Coming soon" in the MVP.
    private static readonly ModuleDefinition Base = new() { Key = "base", Name = "Base App" };
    private static readonly ModuleDefinition AddOn = new() { Key = "add-on", Name = "Add-on App", RequiresKeys = ["base"] };
    private static readonly IReadOnlyList<ModuleDefinition> Pair = [Base, AddOn];

    private static ModuleDefinition Get(string key) => Catalogue.Single(d => d.Key == key);
    private static HashSet<string> Set(params string[] keys) => [.. keys];

    [Fact]
    public void Inventory_and_accounts_and_laundry_are_the_only_buildable_apps()
    {
        Assert.Equal([ModuleCatalogue.InventoryAccounts, ModuleCatalogue.Laundry], Catalogue.Where(d => !d.IsComingSoon).Select(d => d.Key));
        Assert.Equal([ModuleCatalogue.InventoryAccounts], ModuleCatalogue.AlwaysOnKeys);
    }

    [Fact]
    public void Laundry_can_be_set_up_once_inventory_and_accounts_is_active()
    {
        var laundry = Get(ModuleCatalogue.Laundry);

        Assert.Equal("module.requires", ModuleRules.CanEnable(laundry, AnyPlan, NoneActive, Catalogue).Error.Code);
        Assert.True(ModuleRules.CanEnable(laundry, AnyPlan, Set(ModuleCatalogue.InventoryAccounts), Catalogue).IsSuccess);
    }

    [Fact]
    public void Always_on_app_cannot_be_disabled()
    {
        var result = ModuleRules.CanDisable(ModuleCatalogue.InventoryAccounts, Set(ModuleCatalogue.InventoryAccounts), Catalogue);

        Assert.Equal("module.always_on", result.Error.Code);
        Assert.Equal("Inventory & Accounts is always on and cannot be disabled", result.Error.Message);
    }

    [Fact]
    public void Always_on_app_ignores_the_plan_gate()
    {
        var result = ModuleRules.CanEnable(Get(ModuleCatalogue.InventoryAccounts), Set(ModuleCatalogue.Laundry), NoneActive, Catalogue);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(ModuleCatalogue.RetailPos, "Retail POS is coming soon")]
    [InlineData(ModuleCatalogue.Restaurant, "Restaurant POS is coming soon")]
    [InlineData(ModuleCatalogue.Gym, "Gym Management is coming soon")]
    [InlineData(ModuleCatalogue.Waiter, "Waiter Ordering App is coming soon")]
    [InlineData(ModuleCatalogue.VanSales, "Van Sales App is coming soon")]
    [InlineData(ModuleCatalogue.Crm, "CRM is coming soon")]
    public void Coming_soon_modules_cannot_be_enabled(string key, string message)
    {
        var result = ModuleRules.CanEnable(Get(key), AnyPlan, Catalogue.Select(d => d.Key).ToHashSet(), Catalogue);

        Assert.Equal("module.coming_soon", result.Error.Code);
        Assert.Equal(message, result.Error.Message);
    }

    [Fact]
    public void Module_cannot_be_enabled_without_its_required_module()
    {
        var result = ModuleRules.CanEnable(AddOn, AnyPlan, NoneActive, Pair);

        Assert.Equal("module.requires", result.Error.Code);
        Assert.Equal("Requires Base App", result.Error.Message);
    }

    [Fact]
    public void Module_can_be_enabled_when_its_required_module_is_active()
    {
        Assert.True(ModuleRules.CanEnable(AddOn, AnyPlan, Set("base"), Pair).IsSuccess);
    }

    [Fact]
    public void Module_outside_the_plan_is_rejected()
    {
        var result = ModuleRules.CanEnable(Base, Set("add-on"), NoneActive, Pair);

        Assert.Equal("module.not_in_plan", result.Error.Code);
        Assert.Equal("base", result.Error.Args!["module"]);
    }

    [Fact]
    public void Module_inside_the_plan_is_allowed()
    {
        Assert.True(ModuleRules.CanEnable(Base, Set("base"), NoneActive, Pair).IsSuccess);
    }

    [Fact]
    public void Required_module_cannot_be_disabled_while_a_dependent_is_active()
    {
        var result = ModuleRules.CanDisable("base", Set("base", "add-on"), Pair);

        Assert.Equal("module.required_by", result.Error.Code);
        Assert.Equal("Required by Add-on App", result.Error.Message);
    }

    [Fact]
    public void Module_can_be_disabled_when_nothing_depends_on_it()
    {
        Assert.True(ModuleRules.CanDisable("base", Set("base"), Pair).IsSuccess);
    }

    [Fact]
    public void Waiter_still_declares_its_restaurant_dependency()
    {
        Assert.Equal([ModuleCatalogue.Restaurant], Get(ModuleCatalogue.Waiter).RequiresKeys);
    }
}
