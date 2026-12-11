// Module "inventory-accounts" (Inventory & Accounts, spec 5.12): always enabled for every company; other apps use it for
// products, stock and accounting. Inventory (items, suppliers, purchases, stock, reports) in Phase 4, sales invoices in
// Phase 4B, accounts in Phase 5.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Application;
using PosSaas.Modules.InventoryAccounts.Inventory.Endpoints;
using PosSaas.Modules.InventoryAccounts.Sales.Application;
using PosSaas.Modules.InventoryAccounts.Sales.Endpoints;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Numbering;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Modules.InventoryAccounts;

public sealed class InventoryAccountsModule : IModule
{
    public const string ModuleKey = "inventory-accounts";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(InventoryAccountsModule).Assembly);
        services.AddPermissions(InventoryAccountsPermissions.Definitions);
        services.AddDocumentTypes(
            new DocumentTypeDefinition(ItemService.CodeDocumentType, "PRD", IncludeBranchCode: false, IncludeFinancialYear: false),
            new DocumentTypeDefinition(MasterDataService.SupplierCodeDocumentType, "SUP", IncludeBranchCode: false, IncludeFinancialYear: false),
            new DocumentTypeDefinition(PurchaseOrderService.DocumentType, "PO"),
            new DocumentTypeDefinition(PurchaseInvoiceService.DocumentType, "PI"),
            new DocumentTypeDefinition(PurchaseReturnService.DocumentType, "PR"),
            new DocumentTypeDefinition(StockDocumentService.TransferType, "TR"),
            new DocumentTypeDefinition(StockDocumentService.AdjustmentType, "ADJ"));

        services.AddScoped<StockLedger>();
        services.AddScoped<ItemService>();
        services.AddScoped<MasterDataService>();
        services.AddScoped<StockLocationService>();
        services.AddScoped<PurchaseLines>();
        services.AddScoped<PurchaseOrderService>();
        services.AddScoped<PurchaseInvoiceService>();
        services.AddScoped<PurchaseReturnService>();
        services.AddScoped<StockDocumentService>();
        services.AddScoped<InventoryReports>();
        services.AddScoped<AttachmentService>();
        services.AddScoped<SalesInvoiceService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapInventoryEndpoints();
        endpoints.MapSalesEndpoints();
    }
}
