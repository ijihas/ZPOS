// Permission keys owned by the "inventory-accounts" module, with the system roles that get them by default (spec 4.3, 5.12).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Modules.InventoryAccounts;

public static class InventoryAccountsPermissions
{
    public const string ItemsView = "inventory.items.view";
    public const string ItemsManage = "inventory.items.manage";
    public const string PurchasesManage = "inventory.purchases.manage";

    /// <summary>Post purchase invoices and returns (stock and supplier balances change); drafts only need PurchasesManage.</summary>
    public const string PurchasesPost = "inventory.purchases.post";

    public const string ReportsView = "inventory.reports.view";

    /// <summary>Create and edit sales invoice drafts (Phase 4B).</summary>
    public const string SalesManage = "sales.invoices.manage";

    /// <summary>Post sales invoices: stock leaves, payments and customer credit are recorded.</summary>
    public const string SalesPost = "sales.invoices.post";
    public const string StockAdjust = "inventory.stock.adjust";
    public const string StockTransfer = "inventory.stock.transfer";
    public const string AccountsView = "accounts.view";
    public const string AccountsPost = "accounts.post";
    public const string AccountsManualJournal = "accounts.journal.manual";
    public const string AccountsPeriodLock = "accounts.period.lock";

    public static readonly PermissionDefinition[] Definitions =
    [
        new(ItemsView, "inventory", [SystemRole.Manager, SystemRole.Cashier, SystemRole.Staff]),
        new(ItemsManage, "inventory", [SystemRole.Manager]),
        new(PurchasesManage, "inventory", [SystemRole.Manager]),
        new(PurchasesPost, "inventory", [SystemRole.Manager]),
        new(ReportsView, "inventory", [SystemRole.Manager]),
        new(SalesManage, "sales", [SystemRole.Manager, SystemRole.Cashier]),
        new(SalesPost, "sales", [SystemRole.Manager, SystemRole.Cashier]),
        new(StockAdjust, "inventory", [SystemRole.Manager]),
        new(StockTransfer, "inventory", [SystemRole.Manager]),
        new(AccountsView, "accounts", [SystemRole.Manager]),
        new(AccountsPost, "accounts", [SystemRole.Manager]),
        new(AccountsManualJournal, "accounts", []),
        new(AccountsPeriodLock, "accounts", []),
    ];
}
