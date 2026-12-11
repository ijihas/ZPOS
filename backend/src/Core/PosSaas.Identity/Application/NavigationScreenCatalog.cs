namespace PosSaas.Identity.Application;

public sealed record NavigationScreenDefinition(
    string Key,
    string Name,
    string Module,
    string Category,
    string Route,
    string Icon,
    string[] Keywords,
    string? RequiredPermission);

public static class NavigationScreenCatalog
{
    public static readonly IReadOnlyList<NavigationScreenDefinition> All =
    [
        new("customers", "Customer Master", "Masters", "Masters", "/customers", "users", ["customer", "client", "crm"], "customers.view"),
        new("products", "Product Master", "Masters", "Masters", "/catalog", "boxes", ["product", "item", "sku", "catalog", "barcode"], "inventory.items.view"),
        new("companies", "Company", "Masters", "Masters", "/masters/company", "building", ["company", "business"], null),
        new("branches", "Branch", "Masters", "Masters", "/masters/branch", "git-branch", ["branch", "location"], null),
        new("suppliers", "Supplier Master", "Masters", "Masters", "/masters/supplier", "truck", ["supplier", "vendor"], null),
        new("categories", "Category", "Masters", "Masters", "/masters/category", "tags", ["category", "product category"], null),
        new("fiscal-years", "Fiscal Year", "Masters", "Masters", "/masters/fiscal-year", "calendar", ["fiscal year", "fiscal period", "accounting period"], null),
        new("stock-locations", "Stock Location", "Masters", "Masters", "/masters/stock-location", "map-pin", ["stock location", "warehouse"], null),
        new("sales-invoices", "Sales Invoice", "Sales", "Transactions", "/sales/invoices", "file-text", ["invoice", "customer", "sales bill"], null),
        new("new-sales-invoice", "Add Sales Invoice", "Sales", "Transactions", "/sales/invoices/new", "file-plus", ["invoice", "new", "sales"], null),
        new("quotations", "Quotation", "Sales", "Transactions", "/sales/documents/quotation", "file-text", ["quote", "quotation", "sales"], null),
        new("sales-orders", "Sales Order", "Sales", "Transactions", "/sales/documents/sales-order", "file-text", ["sales order", "order"], null),
        new("delivery-notes", "Delivery Note", "Sales", "Transactions", "/sales/documents/delivery-note", "file-text", ["delivery", "dispatch"], null),
        new("delivery-note-returns", "Delivery Note Return", "Sales", "Transactions", "/sales/documents/delivery-note-return", "file-text", ["delivery return", "goods return"], null),
        new("sales-returns", "Sales Return", "Sales", "Transactions", "/sales/documents/sales-return", "file-text", ["sales return", "refund"], null),
        new("purchase-orders", "Purchase Order", "Purchases", "Transactions", "/purchases/documents/purchase-order", "file-text", ["purchase order", "supplier order"], null),
        new("delivery-note-receipts", "Delivery Note Receipt", "Purchases", "Transactions", "/purchases/documents/delivery-note-receipt", "file-text", ["delivery note receipt", "goods received"], null),
        new("delivery-note-receipt-returns", "Delivery Note Receipt Return", "Purchases", "Transactions", "/purchases/documents/delivery-note-receipt-return", "file-text", ["delivery note receipt return", "purchase return"], null),
        new("purchase-returns", "Purchase Return", "Purchases", "Transactions", "/purchases/documents/purchase-return", "file-text", ["purchase return", "supplier return"], null),
        new("purchase-invoices", "Purchase Invoice", "Purchases", "Transactions", "/purchases/invoices", "file-text", ["invoice", "supplier", "purchase bill"], null),
        new("new-purchase-invoice", "Add Purchase Invoice", "Purchases", "Transactions", "/purchases/invoices/new", "file-plus", ["invoice", "new", "purchase"], null),
        new("stock-transfers", "Stock Transfer", "Inventory", "Transactions", "/inventory/documents/stock-transfer", "boxes", ["stock transfer", "warehouse transfer"], null),
        new("stock-adjustments", "Stock Adjustment", "Inventory", "Transactions", "/inventory/documents/stock-adjustment", "boxes", ["stock adjustment", "inventory adjustment"], null),
        new("journal-entries", "Journal", "Accounting", "Transactions", "/accounting/documents/journal", "file-text", ["journal", "journal entry"], null),
        new("contra-vouchers", "Contra", "Accounting", "Transactions", "/accounting/documents/contra", "file-text", ["contra", "contra voucher"], null),
        new("debit-notes", "Debit Note", "Accounting", "Transactions", "/accounting/documents/debit-note", "file-text", ["debit note"], null),
        new("credit-notes", "Credit Note", "Accounting", "Transactions", "/accounting/documents/credit-note", "file-text", ["credit note"], null),
        new("receipts", "Receipt", "Accounting", "Transactions", "/accounting/documents/receipt", "file-text", ["receipt", "payment received"], null),
        new("payments", "Payment", "Accounting", "Transactions", "/accounting/documents/payment", "file-text", ["payment", "supplier payment"], null),
        new("sales-report", "Sales Report", "Reports", "Reports", "/reports/sales", "chart", ["sales", "revenue", "branch"], null),
        new("reports", "Reports", "Reports", "Reports", "/reports", "chart", ["report", "analytics"], null),
        new("accounting-report", "Accounting Report", "Accounting", "Reports", "/accounts", "chart", ["accounting", "ledger", "finance"], null),
        new("orders", "Orders", "Sales", "Transactions", "/orders", "file-text", ["order", "sales"], null),
        new("settings", "Settings", "Settings", "Settings", "/settings", "settings", ["company", "preferences"], null),
        new("pos-invoice-settings", "POS Invoice Settings", "Tools", "Settings", "/tools/pos-invoice-settings", "receipt", ["thermal", "receipt", "pos"], null),
        new("invoice-settings", "Invoice Settings", "Tools", "Settings", "/tools/invoice-settings", "file-text", ["invoice", "print", "template"], null),
        new("voucher-series", "Voucher Series Master", "Tools", "Settings", "/tools/voucher-series", "file-text", ["voucher series", "numbering", "document number"], null),
        new("barcode-designer", "Barcode Designer", "Tools", "Screens & Forms", "/tools/barcode-designer", "barcode", ["barcode", "labels", "products"], null),
        new("restaurant", "Restaurant", "Restaurant", "Screens & Forms", "/restaurant", "utensils", ["restaurant", "food", "table"], null),
        new("restaurant-waiter", "Waiter Screen", "Restaurant", "Screens & Forms", "/pos/restaurant/waiter", "utensils", ["waiter", "restaurant", "table"], null),
        new("restaurant-kitchen", "Kitchen Display", "Restaurant", "Screens & Forms", "/pos/restaurant/kitchen", "utensils", ["kitchen", "restaurant", "kot"], null),
        new("supermarket", "Supermarket", "Supermarket", "Screens & Forms", "/supermarket", "shopping-cart", ["retail", "store"], null),
        new("laundry", "Laundry", "Laundry", "Screens & Forms", "/laundry", "shirt", ["laundry", "service"], null),
        new("van-sales", "Van Sales", "Van Sales", "Screens & Forms", "/apps/van-sales", "shopping-cart", ["van", "sales", "route"], null),
        new("zoho-crm", "Zoho CRM Settings", "Integrations", "Settings", "/integrations/zoho-crm", "plug", ["crm", "integration", "zoho"], null),
    ];

    public static bool CanAccess(NavigationScreenDefinition screen, System.Security.Claims.ClaimsPrincipal user) =>
        screen.RequiredPermission is null
        || user.HasClaim("permission", "*")
        || user.HasClaim("permission", screen.RequiredPermission);

    public static bool TryGet(string key, out NavigationScreenDefinition screen)
    {
        screen = All.FirstOrDefault(item => item.Key == key)!;
        return screen is not null;
    }
}
