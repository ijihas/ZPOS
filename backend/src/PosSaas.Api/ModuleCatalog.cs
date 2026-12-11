// The single list of every module compiled into the host (core, shop and integration).
using PosSaas.Catalog;
using PosSaas.Accounting;
using PosSaas.Customers;
using PosSaas.Identity;
using PosSaas.Inventory;
using PosSaas.Integrations.ZohoCrm;
using PosSaas.ModuleRegistry;
using PosSaas.Modules.Crm;
using PosSaas.Modules.Gym;
using PosSaas.Modules.InventoryAccounts;
using PosSaas.Modules.Laundry;
using PosSaas.Modules.Restaurant;
using PosSaas.Modules.RetailPos;
using PosSaas.Modules.VanSales;
using PosSaas.Modules.Waiter;
using PosSaas.Orders;
using PosSaas.Reports;
using PosSaas.SharedKernel;
using PosSaas.Subscriptions;
using PosSaas.Sync;
using PosSaas.Tenancy;
using PosSaas.Taxes;

namespace PosSaas.Api;

public static class ModuleCatalog
{
    public static IModule[] All() =>
    [
        // Core
        new TenancyModule(),
        new AccountingModule(),
        new InventoryModule(),
        new TaxesModule(),
        new IdentityModule(),
        new ModuleRegistryModule(),
        new SubscriptionsModule(),
        new CatalogModule(),
        new CustomersModule(),
        new OrdersModule(),
        new SyncModule(),
        new ReportsModule(),
        // Shop modules
        new InventoryAccountsModule(),
        new LaundryModule(),
        new RetailPosModule(),
        new RestaurantModule(),
        new GymModule(),
        new WaiterModule(),
        new VanSalesModule(),
        new CrmModule(),
        // Integrations
        new ZohoCrmModule(),
    ];
}
