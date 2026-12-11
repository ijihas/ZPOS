namespace PosSaas.Tenancy.Domain;

public enum VoucherType
{
    SalesInvoice,
    PurchaseInvoice,
    SalesReturn,
    PurchaseReturn,
    ReceiptVoucher,
    PaymentVoucher,
    JournalVoucher,
    StockTransfer,
    StockAdjustment,
    DeliveryNote,
    PurchaseOrder,
    PurchaseOrderReturn,
    DeliveryNoteReceipt,
    DeliveryNoteReceiptReturn,
    Contra,
    DebitNote,
    CreditNote,
}

public sealed record VoucherTypeDefinition(VoucherType Type, string Name, string Prefix);

public static class VoucherTypes
{
    public static readonly IReadOnlyList<VoucherTypeDefinition> All =
    [
        new(VoucherType.SalesInvoice, "Sales Invoice", "SI"),
        new(VoucherType.PurchaseInvoice, "Purchase Invoice", "PI"),
        new(VoucherType.SalesReturn, "Sales Return", "SR"),
        new(VoucherType.PurchaseReturn, "Purchase Return", "PR"),
        new(VoucherType.ReceiptVoucher, "Receipt Voucher", "RV"),
        new(VoucherType.PaymentVoucher, "Payment Voucher", "PV"),
        new(VoucherType.JournalVoucher, "Journal Voucher", "JV"),
        new(VoucherType.StockTransfer, "Stock Transfer", "ST"),
        new(VoucherType.StockAdjustment, "Stock Adjustment", "SA"),
        new(VoucherType.DeliveryNote, "Delivery Note", "DN"),
        new(VoucherType.PurchaseOrder, "Purchase Order", "PO"),
        new(VoucherType.PurchaseOrderReturn, "Purchase Order Return", "POR"),
        new(VoucherType.DeliveryNoteReceipt, "Delivery Note Receipt", "GRN"),
        new(VoucherType.DeliveryNoteReceiptReturn, "Delivery Note Receipt Return", "GRR"),
        new(VoucherType.Contra, "Contra", "CON"),
        new(VoucherType.DebitNote, "Debit Note", "DBN"),
        new(VoucherType.CreditNote, "Credit Note", "CRN"),
    ];

    public static VoucherTypeDefinition Get(VoucherType type) =>
        All.FirstOrDefault(item => item.Type == type)
        ?? throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported voucher type.");
}
