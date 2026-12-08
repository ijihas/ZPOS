// Document types for shared sales documents (spec 5.3); modules add their own (e.g. laundry.order).
namespace PosSaas.Orders;

public static class OrderDocumentTypes
{
    public const string Invoice = "sales.invoice";
    public const string CreditNote = "sales.credit_note";
    public const string PaymentReceipt = "sales.payment_receipt";
}
