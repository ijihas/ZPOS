// Stock documents (spec 5.12): transfers between branches (at cost) and adjustments with a reason. Opening stock is
// recorded straight into the ledger. Events for every posting let Accounts (Phase 5) create journal entries.
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Events;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Domain;

public sealed class StockTransfer : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid FromBranchId { get; set; }
    public Guid ToBranchId { get; set; }
    public DateTime Date { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public string? Notes { get; set; }
    public decimal TotalValue { get; set; }
    public DateTime? PostedAt { get; set; }
    public List<StockTransferLine> Lines { get; set; } = [];
}

public sealed class StockTransferLine : BaseEntity
{
    public Guid StockTransferId { get; set; }
    public int LineNo { get; set; }
    public Guid ItemId { get; set; }
    public string Unit { get; set; } = UnitCodes.Piece;
    public decimal Factor { get; set; } = 1m;
    public decimal Quantity { get; set; }

    /// <summary>Average cost per base unit at the source when posted; the destination receives it at this cost.</summary>
    public decimal UnitCost { get; set; }

    public decimal Value { get; set; }
}

public enum AdjustmentReason
{
    Damage,
    Expiry,
    CountCorrection,
    Theft,
    Sample,
    Other,
}

public sealed class StockAdjustment : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public DateTime Date { get; set; }
    public AdjustmentReason Reason { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public string? Notes { get; set; }

    /// <summary>Signed value of the adjustment (negative for a loss).</summary>
    public decimal TotalValue { get; set; }

    public DateTime? PostedAt { get; set; }
    public List<StockAdjustmentLine> Lines { get; set; } = [];
}

public sealed class StockAdjustmentLine : BaseEntity
{
    public Guid StockAdjustmentId { get; set; }
    public int LineNo { get; set; }
    public Guid ItemId { get; set; }

    /// <summary>Signed change in base units: negative removes stock, positive adds it.</summary>
    public decimal QuantityChange { get; set; }

    /// <summary>For an increase: cost per base unit (null = the current average). For a decrease: the average it left at.</summary>
    public decimal? UnitCost { get; set; }

    public decimal Value { get; set; }
}

// ---- Events (raised on posting, written to the outbox) --------------------------------------------------------------

public sealed record StockLineValue(Guid ItemId, decimal Quantity, decimal UnitCost, decimal Value);

public sealed record PurchaseInvoicePosted(
    Guid PurchaseInvoiceId, string Number, Guid BranchId, Guid SupplierId, DateTime Date,
    decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal, bool InterState, IReadOnlyList<StockLineValue> StockLines) : DomainEvent;

public sealed record PurchaseReturnPosted(
    Guid PurchaseReturnId, string Number, Guid BranchId, Guid SupplierId, DateTime Date,
    decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal, decimal CostValue, IReadOnlyList<StockLineValue> StockLines) : DomainEvent;

public sealed record StockTransferred(Guid StockTransferId, string Number, Guid FromBranchId, Guid ToBranchId, DateTime Date, decimal Value) : DomainEvent;

public sealed record StockAdjusted(Guid StockAdjustmentId, string Number, Guid BranchId, DateTime Date, AdjustmentReason Reason, decimal Value) : DomainEvent;

public sealed record OpeningStockRecorded(Guid BranchId, DateTime Date, decimal Value, IReadOnlyList<StockLineValue> Lines) : DomainEvent;
