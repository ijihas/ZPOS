// Stock per branch (spec 5.12): an append-only ledger of movements and a snapshot per branch and item holding the
// quantity, the weighted average cost and the value. Every outgoing line stores the cost it left at.
using PosSaas.SharedKernel;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Domain;

public enum StockTransactionType
{
    Opening,
    Purchase,
    PurchaseReturn,
    Sale,
    SaleReturn,
    TransferIn,
    TransferOut,
    Adjustment,
}

/// <summary>One movement of one item at one branch. Never updated or deleted: a correction is a new movement.</summary>
public sealed class StockTransaction : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid ItemId { get; set; }
    public StockTransactionType Type { get; set; }

    /// <summary>The business date of the movement (UTC).</summary>
    public DateTime Date { get; set; }

    /// <summary>Signed base-unit quantity: positive in, negative out.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Cost per base unit: the incoming cost, or for an outgoing line the average it left at (4 decimals).</summary>
    public decimal UnitCost { get; set; }

    /// <summary>Quantity × unit cost, signed (2 decimals).</summary>
    public decimal Value { get; set; }

    /// <summary>The snapshot after this movement.</summary>
    public decimal BalanceQuantity { get; set; }

    public decimal BalanceAverageCost { get; set; }

    /// <summary>The movement took the branch's stock below zero (allowed, with a warning; spec 5.12).</summary>
    public bool WentNegative { get; set; }

    /// <summary>The document that caused it, e.g. "purchase_invoice" + id + "PI-BR1-2627-000012".</summary>
    public string ReferenceType { get; set; } = string.Empty;

    public Guid ReferenceId { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? Note { get; set; }
}

/// <summary>Current stock of an item at a branch, kept in step with the ledger inside the posting transaction.</summary>
public sealed class ItemStock : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid ItemId { get; set; }
    public decimal Quantity { get; set; }
    public decimal AverageCost { get; set; }
    public decimal Value { get; set; }
    public DateTime? LastMovementAt { get; set; }
}

/// <summary>
/// Weighted average cost (spec 5.12), pure so it is unit-tested:
///   • in:  new average = (old qty × old average + in qty × in cost) / (old qty + in qty);
///          when the stock was zero or negative the incoming cost becomes the average;
///   • out: leaves at the current average, which does not change;
///   • value = quantity × average (2 decimals); costs keep 4 decimals.
/// </summary>
public static class StockMath
{
    public readonly record struct Position(decimal Quantity, decimal AverageCost)
    {
        public decimal Value => RoundMoney(Quantity * AverageCost);
    }

    public static Position In(Position current, decimal quantity, decimal unitCost)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        var newQuantity = current.Quantity + quantity;
        var average = current.Quantity <= 0 || newQuantity <= 0
            ? unitCost
            : RoundCost((current.Quantity * current.AverageCost + quantity * unitCost) / newQuantity);
        return new Position(newQuantity, average);
    }

    /// <summary>Takes <paramref name="quantity"/> (positive) out; returns the new position and the cost it left at.</summary>
    public static (Position After, decimal UnitCost) Out(Position current, decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        return (current with { Quantity = current.Quantity - quantity }, current.AverageCost);
    }

    public static decimal RoundCost(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);

    public static decimal RoundMoney(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal RoundQuantity(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);
}
