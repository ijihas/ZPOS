// Audit trail for sensitive actions (spec 3.9): staged in the current unit of work and saved with the change.
namespace PosSaas.SharedKernel.Auditing;

public interface IAuditLog
{
    /// <summary>
    /// Stages an audit entry. <paramref name="companyId"/> defaults to the current company; platform-admin actions
    /// pass the affected company. The actor is the current user. Nothing is written until SaveChanges.
    /// </summary>
    void Record(string action, string entityType, Guid? entityId, object? data = null, Guid? companyId = null);

    /// <summary>
    /// Stages an entry that belongs to no company (e.g. a sign-up), stored with an empty company id. The actor defaults to
    /// the current user; pass it when nobody is signed in yet.
    /// </summary>
    void RecordPlatform(string action, string entityType, Guid? entityId, object? data = null, Guid? actorUserId = null);
}

/// <summary>Audit action names, "area.verb".</summary>
public static class AuditActions
{
    public const string RolePermissionsChanged = "role.permissions_changed";
    public const string StaffCreated = "staff.created";
    public const string StaffUpdated = "staff.updated";
    public const string StaffDeactivated = "staff.deactivated";
    public const string StaffReactivated = "staff.reactivated";
    public const string StaffPinChanged = "staff.pin_changed";
    public const string PlanChanged = "subscription.plan_changed";
    public const string CompanySuspended = "company.suspended";
    public const string CompanyReactivated = "company.reactivated";
    public const string CompanyCreated = "company.created";
    public const string UserSignedUp = "user.signed_up";
    public const string ModuleEnabled = "module.enabled";
    public const string ModuleDisabled = "module.disabled";
    public const string BranchCreated = "branch.created";
    public const string BranchUpdated = "branch.updated";
    public const string BranchDeleted = "branch.deleted";
    public const string HeadOfficeChanged = "branch.head_office_changed";
    public const string CompanyProfileUpdated = "company.profile_updated";
    public const string CompanyLogoChanged = "company.logo_changed";
    public const string TaxSettingsChanged = "settings.tax_changed";
    public const string ReceiptSettingsChanged = "settings.receipt_changed";
    public const string NumberingChanged = "settings.numbering_changed";
    public const string PaymentMethodCreated = "payment_method.created";
    public const string PaymentMethodUpdated = "payment_method.updated";
    public const string PaymentMethodDeleted = "payment_method.deleted";
    public const string RoleDiscountChanged = "role.max_discount_changed";
    public const string CustomerCreated = "customer.created";
    public const string CustomerUpdated = "customer.updated";
    public const string CustomerDeleted = "customer.deleted";
    public const string CustomerCreditLimitChanged = "customer.credit_limit_changed";
    public const string ItemCreated = "item.created";
    public const string ItemUpdated = "item.updated";
    public const string ItemDeleted = "item.deleted";
    public const string SupplierCreated = "supplier.created";
    public const string SupplierUpdated = "supplier.updated";
    public const string SupplierDeleted = "supplier.deleted";
    public const string PurchaseOrderStatusChanged = "purchase_order.status_changed";
    public const string PurchasePosted = "purchase.posted";
    public const string PurchaseDraftDeleted = "purchase.draft_deleted";
    public const string PurchaseReturnPosted = "purchase_return.posted";
    public const string StockTransferPosted = "stock.transfer_posted";
    public const string StockAdjustmentPosted = "stock.adjustment_posted";
    public const string OpeningStockRecorded = "stock.opening_recorded";
    public const string SalesInvoicePosted = "sales.invoice_posted";
}
