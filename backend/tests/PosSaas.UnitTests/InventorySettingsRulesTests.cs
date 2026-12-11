using PosSaas.Inventory.Application;
using PosSaas.Inventory.Domain;

namespace PosSaas.UnitTests;

public sealed class InventorySettingsRulesTests
{
    [Fact]
    public void Defaults_are_valid()
    {
        Assert.Empty(InventorySettingsRules.Validate(InventorySettingsValues.Defaults));
    }

    [Fact]
    public void Precision_must_be_within_supported_range()
    {
        var settings = InventorySettingsValues.Defaults with
        {
            Valuation = InventorySettingsValues.Defaults.Valuation with { Precision = 7 },
        };

        var errors = InventorySettingsRules.Validate(settings);

        Assert.Contains("valuation.precision", errors.Keys);
    }

    [Fact]
    public void Batch_and_expiry_require_their_tracking_features()
    {
        var settings = InventorySettingsValues.Defaults with
        {
            BatchAndSerial = InventorySettingsValues.Defaults.BatchAndSerial with
            {
                RequireBatchSelectionDuringSales = true,
                PreventExpiredStockSales = true,
            },
        };

        var errors = InventorySettingsRules.Validate(settings);

        Assert.Contains("batchAndSerial.requireBatchSelectionDuringSales", errors.Keys);
        Assert.Contains("batchAndSerial.preventExpiredStockSales", errors.Keys);
    }

    [Fact]
    public void Negative_warehouse_balance_requires_negative_stock()
    {
        var settings = InventorySettingsValues.Defaults with
        {
            Transactions = InventorySettingsValues.Defaults.Transactions with { AllowNegativeWarehouseBalance = true },
        };

        var errors = InventorySettingsRules.Validate(settings);

        Assert.Contains("transactions.allowNegativeWarehouseBalance", errors.Keys);
    }

    [Fact]
    public void Cost_components_require_landed_cost()
    {
        var settings = InventorySettingsValues.Defaults with
        {
            PurchaseCosts = InventorySettingsValues.Defaults.PurchaseCosts with { IncludeFreightCharges = true },
        };

        var errors = InventorySettingsRules.Validate(settings);

        Assert.Contains("purchaseCosts.includeLandedCost", errors.Keys);
    }
}
