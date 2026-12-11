// Suppliers and purchase documents (spec 5.12): purchase orders (optional), purchase invoices (draft → posted; posting
// adds stock and to the supplier's balance) and purchase returns. Posted documents are read-only.
using PosSaas.SharedKernel;
using PosSaas.Tax;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Domain;

public sealed class Supplier : BaseEntity
{
    /// <summary>Generated as SUP-000001 when not given; unique per company.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }

    /// <summary>GSTIN (India) or TRN (GCC). In India its first two digits are the supplier's GST state.</summary>
    public string? TaxNumber { get; set; }

    /// <summary>India: GST state for CGST/SGST vs IGST on purchases.</summary>
    public string? StateCode { get; set; }

    /// <summary>Days until a purchase invoice is due (0 = on receipt).</summary>
    public int PaymentTermsDays { get; set; }

    /// <summary>What the company owed the supplier when it was set up.</summary>
    public decimal OpeningBalance { get; set; }

    /// <summary>
    /// What the company owes the supplier now: opening balance + posted invoices − posted returns. Payments arrive with
    /// Accounts (Phase 5).
    /// </summary>
    public decimal Balance { get; set; }

    public bool IsActive { get; set; } = true;
}

public enum DocumentStatus
{
    Draft,

    /// <summary>Transient: claimed by a posting in progress (makes posting idempotent).</summary>
    Posting,

    Posted,
    Cancelled,
}

public enum PurchaseOrderStatus
{
    Draft,
    Open,
    Closed,
    Cancelled,
}

/// <summary>Fields shared by purchase invoice, return and order lines; quantities are in <see cref="Unit"/>.</summary>
public abstract class PurchaseLineBase : BaseEntity
{
    public int LineNo { get; set; }
    public Guid ItemId { get; set; }
    public string Unit { get; set; } = UnitCodes.Piece;

    /// <summary>Base units per <see cref="Unit"/> (1 for the base unit).</summary>
    public decimal Factor { get; set; } = 1m;

    public decimal Quantity { get; set; }

    /// <summary>Price per <see cref="Unit"/>, as entered (inclusive or exclusive of tax per the document).</summary>
    public decimal Rate { get; set; }

    public DiscountKind? DiscountKind { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal TaxRate { get; set; }

    // Calculated by the tax engine on save.
    public decimal Gross { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal Taxable { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal Total { get; set; }
}

/// <summary>Totals and tax shared by the purchase documents.</summary>
public abstract class PurchaseDocumentBase : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public DateTime Date { get; set; }
    public bool PricesIncludeTax { get; set; }

    /// <summary>India: purchased from another state (IGST).</summary>
    public bool InterState { get; set; }

    public string? Notes { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DiscountTotal { get; set; }
    public decimal TaxableTotal { get; set; }
    public decimal TaxTotal { get; set; }
    public decimal GrandTotal { get; set; }
}

public sealed class PurchaseOrder : PurchaseDocumentBase
{
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public DateTime? ExpectedDate { get; set; }
    public List<PurchaseOrderLine> Lines { get; set; } = [];
}

public sealed class PurchaseOrderLine : PurchaseLineBase
{
    public Guid PurchaseOrderId { get; set; }

    /// <summary>Quantity (in <see cref="PurchaseLineBase.Unit"/>) already received on posted invoices.</summary>
    public decimal ReceivedQuantity { get; set; }
}

public sealed class PurchaseInvoice : PurchaseDocumentBase
{
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public string SupplierInvoiceNumber { get; set; } = string.Empty;
    public DateTime SupplierInvoiceDate { get; set; }
    public DateTime? DueDate { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public DateTime? PostedAt { get; set; }
    public Guid? PostedByUserId { get; set; }

    /// <summary>Posted although another invoice of the supplier has the same number (the user confirmed it).</summary>
    public bool DuplicateConfirmed { get; set; }

    public List<PurchaseInvoiceLine> Lines { get; set; } = [];
}

public sealed class PurchaseInvoiceLine : PurchaseLineBase
{
    public Guid PurchaseInvoiceId { get; set; }

    /// <summary>Received free of charge (in the line's unit): adds stock, lowers the cost per unit.</summary>
    public decimal FreeQuantity { get; set; }

    public Guid? PurchaseOrderLineId { get; set; }

    /// <summary>Cost per base unit taken into stock on posting (taxable ÷ base quantity incl. free).</summary>
    public decimal UnitCost { get; set; }
}

public sealed class PurchaseReturn : PurchaseDocumentBase
{
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;
    public Guid? PurchaseInvoiceId { get; set; }
    public string? Reason { get; set; }
    public DateTime? PostedAt { get; set; }
    public List<PurchaseReturnLine> Lines { get; set; } = [];
}

public sealed class PurchaseReturnLine : PurchaseLineBase
{
    public Guid PurchaseReturnId { get; set; }

    /// <summary>Average cost per base unit the stock left at.</summary>
    public decimal UnitCost { get; set; }
}

/// <summary>A file attached to an inventory document (supplier invoice scan, delivery note, item sheet).</summary>
public sealed class DocumentAttachment : BaseEntity
{
    /// <summary>"purchase_invoice", "purchase_order", "purchase_return".</summary>
    public string DocumentType { get; set; } = string.Empty;

    public Guid DocumentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public string StoragePath { get; set; } = string.Empty;
}
