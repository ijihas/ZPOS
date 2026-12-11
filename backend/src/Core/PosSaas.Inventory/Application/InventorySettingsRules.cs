using PosSaas.Inventory.Domain;

namespace PosSaas.Inventory.Application;

public static class InventorySettingsRules
{
    public static Dictionary<string, string[]> Validate(InventorySettingsValues? settings)
    {
        var errors = new Dictionary<string, string[]>();
        if (settings is null)
        {
            errors["settings"] = ["Inventory settings are required."];
            return errors;
        }

        if (settings.Valuation is null)
            errors["valuation"] = ["Stock valuation settings are required."];
        else
        {
            if (!Enum.IsDefined(settings.Valuation.Method))
                errors["valuation.method"] = ["Select a supported valuation method."];
            if (!Enum.IsDefined(settings.Valuation.Scope))
                errors["valuation.scope"] = ["Select a supported valuation scope."];
            if (settings.Valuation.Precision is < 0 or > 6)
                errors["valuation.precision"] = ["Precision must be between 0 and 6 decimal places."];
            if (!Enum.IsDefined(settings.Valuation.CostCalculation))
                errors["valuation.costCalculation"] = ["Select a supported cost calculation mode."];
            if (!Enum.IsDefined(settings.Valuation.RevaluationMethod))
                errors["valuation.revaluationMethod"] = ["Select a supported revaluation method."];
        }

        if (settings.StockControl is null)
            errors["stockControl"] = ["Stock control settings are required."];

        if (settings.PurchaseCosts is null)
            errors["purchaseCosts"] = ["Purchase cost settings are required."];
        else
        {
            if (!Enum.IsDefined(settings.PurchaseCosts.AllocationMethod))
                errors["purchaseCosts.allocationMethod"] = ["Select a supported allocation method."];
            if (!settings.PurchaseCosts.IncludeLandedCost
                && (settings.PurchaseCosts.IncludeFreightCharges
                    || settings.PurchaseCosts.IncludeHandlingCharges
                    || settings.PurchaseCosts.IncludeNonRecoverableTax
                    || settings.PurchaseCosts.EnableAdditionalCostAllocation))
                errors["purchaseCosts.includeLandedCost"] = ["Enable landed cost before configuring its cost components or allocation."];
        }

        if (settings.ReturnsAndAdjustments is null)
            errors["returnsAndAdjustments"] = ["Returns and adjustment settings are required."];
        else if (!settings.ReturnsAndAdjustments.EnableStockAdjustment
            && (settings.ReturnsAndAdjustments.RequireApprovalForStockAdjustment
                || settings.ReturnsAndAdjustments.RequireReasonForStockAdjustment))
            errors["returnsAndAdjustments.enableStockAdjustment"] = ["Enable stock adjustments before requiring their approval or reason."];

        if (settings.BatchAndSerial is null)
            errors["batchAndSerial"] = ["Batch and serial settings are required."];
        else
        {
            if (settings.BatchAndSerial.RequireBatchSelectionDuringSales && !settings.BatchAndSerial.EnableBatchTracking)
                errors["batchAndSerial.requireBatchSelectionDuringSales"] = ["Enable batch tracking before requiring batch selection during sales."];
            if (settings.BatchAndSerial.PreventExpiredStockSales && !settings.BatchAndSerial.EnableExpiryDateTracking)
                errors["batchAndSerial.preventExpiredStockSales"] = ["Enable expiry tracking before preventing expired stock sales."];
        }

        if (settings.Transactions is null)
            errors["transactions"] = ["Stock transaction settings are required."];
        else if (settings.Transactions.AllowNegativeWarehouseBalance
            && (settings.StockControl is null || !settings.StockControl.EnableNegativeStock))
            errors["transactions.allowNegativeWarehouseBalance"] = ["Enable negative stock before allowing negative warehouse balances."];

        return errors;
    }
}
