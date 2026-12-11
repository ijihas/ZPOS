namespace PosSaas.Inventory.Domain;

/// <summary>Defines the company's default stock issue costing method.</summary>
public enum InventoryValuationMethod
{
    Fifo,
    MovingWeightedAverage,
}

/// <summary>Defines whether a valuation balance is shared by item or separated by warehouse.</summary>
public enum InventoryValuationScope
{
    Item,
    ItemWarehouse,
}

/// <summary>Defines how inventory revaluation requests are handled.</summary>
public enum InventoryRevaluationMethod
{
    Automatic,
    ManualApproval,
}

/// <summary>Defines the supported inventory cost calculation mode.</summary>
public enum InventoryCostCalculation
{
    Automatic,
}

/// <summary>Defines the basis used to allocate additional purchase costs.</summary>
public enum InventoryCostAllocationMethod
{
    Quantity,
    Value,
    Weight,
    Volume,
    Manual,
}

/// <summary>Stock valuation behavior selected for the company.</summary>
public sealed record StockValuationSettings(
    InventoryValuationMethod Method,
    InventoryValuationScope Scope,
    int Precision,
    InventoryCostCalculation CostCalculation,
    InventoryRevaluationMethod RevaluationMethod);

/// <summary>Stock availability, timing, warehouse, and approval preferences.</summary>
public sealed record StockControlSettings(
    bool EnableNegativeStock,
    bool AllowBackdatedTransactions,
    bool EnableStockReservation,
    bool EnableMultiWarehouseStock,
    bool EnableBranchWiseStock,
    bool EnableAutomaticStockRevaluation,
    bool RequireWarehouseSelection,
    bool RequireStockApproval);

/// <summary>Purchase-related costs included in inventory valuation.</summary>
public sealed record PurchaseCostSettings(
    bool IncludeLandedCost,
    bool IncludeFreightCharges,
    bool IncludeHandlingCharges,
    bool IncludeNonRecoverableTax,
    bool ExcludeRecoverableVat,
    bool EnablePurchaseCostRevaluation,
    bool EnableAdditionalCostAllocation,
    InventoryCostAllocationMethod AllocationMethod);

/// <summary>Return and stock adjustment preferences.</summary>
public sealed record ReturnAndAdjustmentSettings(
    bool RestoreSalesReturnAtOriginalCogs,
    bool ReversePurchaseReturnAtOriginalReceiptCost,
    bool EnablePartialReturns,
    bool EnableStockAdjustment,
    bool RequireApprovalForStockAdjustment,
    bool RequireReasonForStockAdjustment,
    bool EnableDamagedStockTracking);

/// <summary>Batch, serial, expiry, manufacturing, and warranty preferences.</summary>
public sealed record BatchAndSerialSettings(
    bool EnableBatchTracking,
    bool EnableSerialNumberTracking,
    bool EnableExpiryDateTracking,
    bool EnableManufacturingDate,
    bool EnableWarrantyTracking,
    bool RequireBatchSelectionDuringSales,
    bool PreventExpiredStockSales);

/// <summary>Inventory ledger, accounting, reconciliation, and transfer preferences.</summary>
public sealed record StockTransactionSettings(
    bool AutomaticStockLedgerPosting,
    bool AutomaticInventoryAccounting,
    bool RequireStockReconciliation,
    bool AllowNegativeWarehouseBalance,
    bool EnableInterBranchStockTransfer,
    bool EnableInterWarehouseTransfer,
    bool RequireTransferApproval,
    bool EnableOpeningStockImport);

/// <summary>All company-level inventory configuration values.</summary>
public sealed record InventorySettingsValues(
    StockValuationSettings Valuation,
    StockControlSettings StockControl,
    PurchaseCostSettings PurchaseCosts,
    ReturnAndAdjustmentSettings ReturnsAndAdjustments,
    BatchAndSerialSettings BatchAndSerial,
    StockTransactionSettings Transactions)
{
    /// <summary>Server-provided initial values used before a company saves its settings.</summary>
    public static InventorySettingsValues Defaults { get; } = new(
        new(InventoryValuationMethod.MovingWeightedAverage, InventoryValuationScope.Item, 3,
            InventoryCostCalculation.Automatic, InventoryRevaluationMethod.ManualApproval),
        new(false, false, false, false, false, false, true, false),
        new(false, false, false, false, true, false, false, InventoryCostAllocationMethod.Value),
        new(true, true, true, true, false, true, false),
        new(false, false, false, false, false, false, false),
        new(true, false, false, false, false, false, false, false));
}
