// Sales invoices (Phase 4B; spec 5.2, 5.4–5.6, 5.12): a sale to a customer or a walk-in buyer, priced by the tax engine,
// paid by one or more methods with the rest on the customer's account. Posting takes the stock out at average cost
// (stored per line as the cost of goods sold) and raises SalesInvoicePosted for Accounts.
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Events;
using PosSaas.Tax;

namespace PosSaas.Modules.InventoryAccounts.Sales.Domain;

public sealed class SalesInvoice : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public DateTime Date { get; set; }

    /// <summary>Null for a walk-in buyer (who must pay in full).</summary>
    public Guid? CustomerId { get; set; }

    // Snapshot of the buyer as printed on the invoice (a walk-in buyer may only have a name).
    public string CustomerName { get; set; } = string.Empty;
    public string? CustomerPhone { get; set; }
    public string? CustomerTaxNumber { get; set; }

    /// <summary>India: the place of supply (GST state); differs from the company's → IGST.</summary>
    public string? CustomerStateCode { get; set; }

    public bool PricesIncludeTax { get; set; }
    public bool InterState { get; set; }
    public DiscountKind? BillDiscountKind { get; set; }
    public decimal BillDiscountValue { get; set; }
    public string? Notes { get; set; }

    public decimal Subtotal { get; set; }
    public decimal LineDiscountTotal { get; set; }
    public decimal BillDiscountTotal { get; set; }
    public decimal TaxableTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }

    /// <summary>Paid when posted (sum of the payments).</summary>
    public decimal AmountPaid { get; set; }

    /// <summary>Left on the customer's account when posted.</summary>
    public decimal BalanceDue { get; set; }

    /// <summary>Cost of goods sold: the stock's average cost when posted.</summary>
    public decimal CostTotal { get; set; }

    public DateTime? PostedAt { get; set; }
    public Guid? PostedByUserId { get; set; }

    public List<SalesInvoiceLine> Lines { get; set; } = [];
    public List<SalesInvoicePayment> Payments { get; set; } = [];
}

public sealed class SalesInvoiceLine : BaseEntity
{
    public Guid SalesInvoiceId { get; set; }
    public int LineNo { get; set; }
    public Guid ItemId { get; set; }
    public string Unit { get; set; } = UnitCodes.Piece;
    public decimal Factor { get; set; } = 1m;
    public decimal Quantity { get; set; }

    /// <summary>Price per unit, as entered (inclusive or exclusive of tax per the invoice).</summary>
    public decimal Rate { get; set; }

    public DiscountKind? DiscountKind { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal TaxRate { get; set; }

    // Calculated by the tax engine.
    public decimal Gross { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal BillDiscountShare { get; set; }
    public decimal Taxable { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }

    /// <summary>Average cost per base unit the stock left at (set when posted).</summary>
    public decimal UnitCost { get; set; }

    public decimal CostValue { get; set; }
}

public sealed class SalesInvoicePayment : BaseEntity
{
    public Guid SalesInvoiceId { get; set; }
    public Guid PaymentMethodId { get; set; }

    // Snapshot of the method (it can be renamed later).
    public string MethodName { get; set; } = string.Empty;
    public string MethodKind { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    /// <summary>Card slip, UPI or transfer reference.</summary>
    public string? Reference { get; set; }
}

public sealed record SalesPaymentValue(string MethodKind, string MethodName, decimal Amount);

public sealed record SalesInvoicePosted(
    Guid SalesInvoiceId, string Number, Guid BranchId, Guid? CustomerId, DateTime Date, decimal TaxableTotal, decimal TaxTotal,
    decimal GrandTotal, decimal CostTotal, bool InterState, decimal BalanceDue, IReadOnlyList<SalesPaymentValue> Payments,
    IReadOnlyList<StockLineValue> StockLines) : DomainEvent;
