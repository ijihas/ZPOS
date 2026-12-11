// HTTP endpoints for the inventory part of Inventory & Accounts, under /api/inventory (module always active).
// Reading items needs inventory.items.view; changing them inventory.items.manage; purchases inventory.purchases.manage
// (posting inventory.purchases.post); transfers and adjustments their own permissions; reports inventory.reports.view.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using PosSaas.Modules.InventoryAccounts.Inventory.Application;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Modules;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;
using PosSaas.SharedKernel.Storage;
using PosSaas.Tenancy.Application;
using P = PosSaas.Modules.InventoryAccounts.InventoryAccountsPermissions;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Endpoints;

internal static class InventoryEndpoints
{
    public static void MapInventoryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var api = endpoints.MapGroup("/api/inventory").WithTags("Inventory")
            .RequireAuthorization(AuthPolicies.CompanySelected).RequireModule(InventoryAccountsModule.ModuleKey);

        MapItems(api);
        MapMasters(api);
        MapPurchases(api);
        MapStock(api);
        MapReports(api);

        // Item images are public (POS screens, shared receipts); names are unguessable and checked.
        endpoints.MapGet("/api/item-images/{companyId}/{name}", async (string companyId, string name, IFileStorage files, HttpContext http, CancellationToken ct) =>
            {
                if (!Guid.TryParseExact(companyId, "N", out var id) || !LogoFiles.IsValidName(name)) return Results.NotFound();
                if (await files.OpenAsync(ItemImages.StoragePath(id, name), ct) is not { } stream) return Results.NotFound();
                http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                return Results.Stream(stream, LogoFiles.ContentType(name));
            })
            .WithTags("Inventory").AllowAnonymous();
    }

    private static void MapItems(RouteGroupBuilder api)
    {
        var items = api.MapGroup("/items");
        items.MapGet("/", async ([AsParameters] ItemQueryParams q, ItemService s, CancellationToken ct) =>
            TypedResults.Ok(await s.ListAsync(new ItemQuery(q.Search, q.CategoryId, q.BrandId, q.Type, q.Active, q.Stock, q.BranchId, q.Page ?? 1, q.PageSize ?? 25), ct)))
            .RequirePermission(P.ItemsView);
        items.MapGet("/search", async (string? q, Guid? branchId, bool? stockOnly, ItemService s, CancellationToken ct) =>
            TypedResults.Ok(await s.SearchAsync(q, branchId, stockOnly ?? false, ct))).RequirePermission(P.ItemsView);
        items.MapGet("/lookup", async (string barcode, Guid? branchId, ItemService s, CancellationToken ct) =>
            (await s.LookupBarcodeAsync(barcode, branchId, ct)).ToHttp()).RequirePermission(P.ItemsView);
        items.MapGet("/units", () => TypedResults.Ok(UnitCodes.All)).RequirePermission(P.ItemsView);
        items.MapPost("/import", async (ImportItemsRequest r, ItemService s, PosSaas.SharedKernel.Localization.IMessageLocalizer messages, CancellationToken ct) =>
            (await s.ImportAsync(r, messages.Translate, ct)).ToHttp()).RequirePermission(P.ItemsManage);
        items.MapGet("/{id:guid}", async (Guid id, ItemService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp()).RequirePermission(P.ItemsView);
        items.MapPost("/", async (SaveItemRequest r, ItemService s, CancellationToken ct) =>
            (await s.CreateAsync(r, ct)).ToCreated(i => $"/api/inventory/items/{i.Id}")).RequirePermission(P.ItemsManage);
        items.MapPut("/{id:guid}", async (Guid id, SaveItemRequest r, ItemService s, CancellationToken ct) => (await s.UpdateAsync(id, r, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);
        items.MapDelete("/{id:guid}", async (Guid id, ItemService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);
        items.MapPost("/{id:guid}/image", async (Guid id, IFormFile file, ItemService s, CancellationToken ct) =>
            {
                await using var stream = file.OpenReadStream();
                return (await s.SetImageAsync(id, stream, file.Length, ct)).ToHttp();
            })
            .RequirePermission(P.ItemsManage).DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(ItemService.MaxImageBytes + 64 * 1024));
        items.MapDelete("/{id:guid}/image", async (Guid id, ItemService s, CancellationToken ct) => (await s.RemoveImageAsync(id, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);
    }

    private static void MapMasters(RouteGroupBuilder api)
    {
        api.MapGet("/categories", async (MasterDataService s, CancellationToken ct) => TypedResults.Ok(await s.CategoriesAsync(ct))).RequirePermission(P.ItemsView);
        api.MapPost("/categories", async (SaveCategoryRequest r, MasterDataService s, CancellationToken ct) => (await s.SaveCategoryAsync(null, r, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);
        api.MapPut("/categories/{id:guid}", async (Guid id, SaveCategoryRequest r, MasterDataService s, CancellationToken ct) =>
            (await s.SaveCategoryAsync(id, r, ct)).ToHttp()).RequirePermission(P.ItemsManage);
        api.MapDelete("/categories/{id:guid}", async (Guid id, MasterDataService s, CancellationToken ct) => (await s.DeleteCategoryAsync(id, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);

        api.MapGet("/stock-locations", async (Guid? branchId, StockLocationService s, CancellationToken ct) => TypedResults.Ok(await s.ListAsync(branchId, ct)))
            .RequirePermission(P.ItemsView);
        api.MapPost("/stock-locations", async (SaveStockLocationRequest r, StockLocationService s, CancellationToken ct) =>
            (await s.SaveAsync(null, r, ct)).ToCreated(x => $"/api/inventory/stock-locations/{x.Id}")).RequirePermission(P.ItemsManage);
        api.MapPut("/stock-locations/{id:guid}", async (Guid id, SaveStockLocationRequest r, StockLocationService s, CancellationToken ct) =>
            (await s.SaveAsync(id, r, ct)).ToHttp()).RequirePermission(P.ItemsManage);
        api.MapDelete("/stock-locations/{id:guid}", async (Guid id, StockLocationService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);

        api.MapGet("/brands", async (MasterDataService s, CancellationToken ct) => TypedResults.Ok(await s.BrandsAsync(ct))).RequirePermission(P.ItemsView);
        api.MapPost("/brands", async (SaveBrandRequest r, MasterDataService s, CancellationToken ct) => (await s.SaveBrandAsync(null, r, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);
        api.MapPut("/brands/{id:guid}", async (Guid id, SaveBrandRequest r, MasterDataService s, CancellationToken ct) =>
            (await s.SaveBrandAsync(id, r, ct)).ToHttp()).RequirePermission(P.ItemsManage);
        api.MapDelete("/brands/{id:guid}", async (Guid id, MasterDataService s, CancellationToken ct) => (await s.DeleteBrandAsync(id, ct)).ToHttp())
            .RequirePermission(P.ItemsManage);

        api.MapGet("/suppliers", async (string? search, bool? active, MasterDataService s, CancellationToken ct) =>
            TypedResults.Ok(await s.SuppliersAsync(search, active, ct))).RequirePermission(P.PurchasesManage);
        api.MapGet("/suppliers/{id:guid}", async (Guid id, MasterDataService s, CancellationToken ct) => (await s.SupplierAsync(id, ct)).ToHttp())
            .RequirePermission(P.PurchasesManage);
        api.MapPost("/suppliers", async (SaveSupplierRequest r, MasterDataService s, CancellationToken ct) =>
            (await s.SaveSupplierAsync(null, r, ct)).ToCreated(x => $"/api/inventory/suppliers/{x.Id}")).RequirePermission(P.PurchasesManage);
        api.MapPut("/suppliers/{id:guid}", async (Guid id, SaveSupplierRequest r, MasterDataService s, CancellationToken ct) =>
            (await s.SaveSupplierAsync(id, r, ct)).ToHttp()).RequirePermission(P.PurchasesManage);
        api.MapDelete("/suppliers/{id:guid}", async (Guid id, MasterDataService s, CancellationToken ct) => (await s.DeleteSupplierAsync(id, ct)).ToHttp())
            .RequirePermission(P.PurchasesManage);
    }

    private static void MapPurchases(RouteGroupBuilder api)
    {
        var invoices = api.MapGroup("/purchase-invoices").RequirePermission(P.PurchasesManage);
        invoices.MapGet("/", async (string? search, DocumentStatus? status, Guid? supplierId, DateTime? from, DateTime? to, int? page, int? pageSize,
            PurchaseInvoiceService s, CancellationToken ct) => TypedResults.Ok(await s.ListAsync(search, status, supplierId, from, to, page ?? 1, pageSize ?? 25, ct)));
        invoices.MapGet("/duplicate-check", async (Guid supplierId, string supplierInvoiceNumber, Guid? exceptId, PurchaseInvoiceService s, CancellationToken ct) =>
            TypedResults.Ok(new { duplicate = await s.FindDuplicateAsync(supplierId, supplierInvoiceNumber, exceptId, ct) }));
        invoices.MapGet("/{id:guid}", async (Guid id, PurchaseInvoiceService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp());
        invoices.MapPost("/", async (SavePurchaseInvoiceRequest r, PurchaseInvoiceService s, CancellationToken ct) =>
            (await s.CreateAsync(r, ct)).ToCreated(x => $"/api/inventory/purchase-invoices/{x.Id}"));
        invoices.MapPut("/{id:guid}", async (Guid id, SavePurchaseInvoiceRequest r, PurchaseInvoiceService s, CancellationToken ct) => (await s.UpdateAsync(id, r, ct)).ToHttp());
        invoices.MapDelete("/{id:guid}", async (Guid id, PurchaseInvoiceService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp());
        invoices.MapPost("/{id:guid}/post", async (Guid id, PostPurchaseInvoiceRequest? r, PurchaseInvoiceService s, CancellationToken ct) =>
            (await s.PostAsync(id, r ?? new PostPurchaseInvoiceRequest(), ct)).ToHttp()).RequirePermission(P.PurchasesPost);

        var orders = api.MapGroup("/purchase-orders").RequirePermission(P.PurchasesManage);
        orders.MapGet("/", async (Guid? supplierId, PurchaseOrderStatus? status, bool? openOnly, PurchaseOrderService s, CancellationToken ct) =>
            TypedResults.Ok(await s.ListAsync(supplierId, status, openOnly ?? false, ct)));
        orders.MapGet("/{id:guid}", async (Guid id, PurchaseOrderService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp());
        orders.MapGet("/{id:guid}/open-lines", async (Guid id, PurchaseOrderService s, CancellationToken ct) => (await s.OpenLinesAsync(id, ct)).ToHttp());
        orders.MapPost("/", async (SavePurchaseOrderRequest r, PurchaseOrderService s, CancellationToken ct) =>
            (await s.SaveAsync(null, r, ct)).ToCreated(x => $"/api/inventory/purchase-orders/{x.Id}"));
        orders.MapPut("/{id:guid}", async (Guid id, SavePurchaseOrderRequest r, PurchaseOrderService s, CancellationToken ct) => (await s.SaveAsync(id, r, ct)).ToHttp());
        orders.MapPost("/{id:guid}/status", async (Guid id, StatusRequest r, PurchaseOrderService s, CancellationToken ct) =>
            (await s.SetStatusAsync(id, r.Status, ct)).ToHttp());

        var returns = api.MapGroup("/purchase-returns").RequirePermission(P.PurchasesManage);
        returns.MapGet("/", async (Guid? supplierId, PurchaseReturnService s, CancellationToken ct) => TypedResults.Ok(await s.ListAsync(supplierId, ct)));
        returns.MapGet("/{id:guid}", async (Guid id, PurchaseReturnService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp());
        returns.MapPost("/", async (SavePurchaseReturnRequest r, PurchaseReturnService s, CancellationToken ct) =>
            (await s.SaveAsync(null, r, ct)).ToCreated(x => $"/api/inventory/purchase-returns/{x.Id}"));
        returns.MapPut("/{id:guid}", async (Guid id, SavePurchaseReturnRequest r, PurchaseReturnService s, CancellationToken ct) => (await s.SaveAsync(id, r, ct)).ToHttp());
        returns.MapPost("/{id:guid}/post", async (Guid id, PurchaseReturnService s, CancellationToken ct) => (await s.PostAsync(id, ct)).ToHttp())
            .RequirePermission(P.PurchasesPost);

        var attachments = api.MapGroup("/attachments").RequirePermission(P.PurchasesManage);
        attachments.MapGet("/{documentType}/{documentId:guid}", async (string documentType, Guid documentId, AttachmentService s, CancellationToken ct) =>
            TypedResults.Ok(await s.ListAsync(documentType, documentId, ct)));
        attachments.MapPost("/{documentType}/{documentId:guid}", async (string documentType, Guid documentId, IFormFile file, AttachmentService s, CancellationToken ct) =>
            {
                await using var stream = file.OpenReadStream();
                return (await s.AddAsync(documentType, documentId, file.FileName, stream, file.Length, ct)).ToHttp();
            })
            .DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(AttachmentService.MaxBytes + 64 * 1024));
        attachments.MapGet("/{id:guid}", async (Guid id, AttachmentService s, CancellationToken ct) =>
            await s.OpenAsync(id, ct) is { IsSuccess: true } r ? Results.File(r.Value.Content, r.Value.ContentType, r.Value.FileName) : AttachmentService.NotFound.ToProblem());
        attachments.MapDelete("/{id:guid}", async (Guid id, AttachmentService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp());
    }

    private static void MapStock(RouteGroupBuilder api)
    {
        var transfers = api.MapGroup("/transfers").RequirePermission(P.StockTransfer);
        transfers.MapGet("/", async (StockDocumentService s, CancellationToken ct) => TypedResults.Ok(await s.TransfersAsync(ct)));
        transfers.MapGet("/{id:guid}", async (Guid id, StockDocumentService s, CancellationToken ct) => (await s.TransferAsync(id, ct)).ToHttp());
        transfers.MapPost("/", async (SaveTransferRequest r, StockDocumentService s, CancellationToken ct) =>
            (await s.SaveTransferAsync(null, r, ct)).ToCreated(x => $"/api/inventory/transfers/{x.Id}"));
        transfers.MapPut("/{id:guid}", async (Guid id, SaveTransferRequest r, StockDocumentService s, CancellationToken ct) => (await s.SaveTransferAsync(id, r, ct)).ToHttp());
        transfers.MapPost("/{id:guid}/post", async (Guid id, StockDocumentService s, CancellationToken ct) => (await s.PostTransferAsync(id, ct)).ToHttp());

        var adjustments = api.MapGroup("/adjustments").RequirePermission(P.StockAdjust);
        adjustments.MapGet("/", async (StockDocumentService s, CancellationToken ct) => TypedResults.Ok(await s.AdjustmentsAsync(ct)));
        adjustments.MapGet("/{id:guid}", async (Guid id, StockDocumentService s, CancellationToken ct) => (await s.AdjustmentAsync(id, ct)).ToHttp());
        adjustments.MapPost("/", async (SaveAdjustmentRequest r, StockDocumentService s, CancellationToken ct) =>
            (await s.SaveAdjustmentAsync(null, r, ct)).ToCreated(x => $"/api/inventory/adjustments/{x.Id}"));
        adjustments.MapPut("/{id:guid}", async (Guid id, SaveAdjustmentRequest r, StockDocumentService s, CancellationToken ct) => (await s.SaveAdjustmentAsync(id, r, ct)).ToHttp());
        adjustments.MapPost("/{id:guid}/post", async (Guid id, StockDocumentService s, CancellationToken ct) => (await s.PostAdjustmentAsync(id, ct)).ToHttp());

        api.MapPost("/opening-stock", async (OpeningStockRequest r, StockDocumentService s, CancellationToken ct) => (await s.RecordOpeningAsync(r, ct)).ToHttp())
            .RequirePermission(P.StockAdjust);
    }

    private static void MapReports(RouteGroupBuilder api)
    {
        var reports = api.MapGroup("/reports").RequirePermission(P.ReportsView);

        reports.MapGet("/stock-on-hand", async ([AsParameters] ReportParams p, InventoryReports r, CancellationToken ct) =>
        {
            var rows = await r.StockOnHandAsync(p.Filter, lowOnly: false, ct);
            return p.Csv ? File(InventoryReports.Csv(rows, ("Code", x => x.Code), ("Item", x => x.Name), ("Category", x => x.Category),
                ("Branch", x => x.BranchName), ("Unit", x => x.Unit), ("Quantity", x => x.Quantity), ("Average cost", x => x.AverageCost),
                ("Value", x => x.Value)), "stock-on-hand.csv") : TypedResults.Ok(rows);
        });
        reports.MapGet("/low-stock", async ([AsParameters] ReportParams p, InventoryReports r, CancellationToken ct) =>
        {
            var rows = await r.LowStockAsync(p.Filter, ct);
            return p.Csv ? File(InventoryReports.Csv(rows, ("Code", x => x.Code), ("Item", x => x.Name), ("Branch", x => x.BranchName),
                ("Quantity", x => x.Quantity), ("Reorder level", x => x.ReorderLevel)), "low-stock.csv") : TypedResults.Ok(rows);
        });
        reports.MapGet("/valuation", async ([AsParameters] ReportParams p, InventoryReports r, CancellationToken ct) =>
        {
            var rows = await r.ValuationAsync(p.Filter, ct);
            return p.Csv ? File(InventoryReports.Csv(rows, ("Category", x => x.Category), ("Items", x => x.Items), ("Quantity", x => x.Quantity),
                ("Value", x => x.Value)), "stock-valuation.csv") : TypedResults.Ok(rows);
        });
        reports.MapGet("/movement", async ([AsParameters] ReportParams p, InventoryReports r, CancellationToken ct) =>
        {
            var rows = await r.MovementAsync(p.Filter, ct);
            return p.Csv ? File(InventoryReports.Csv(rows, ("Date", x => x.Date), ("Code", x => x.ItemCode), ("Item", x => x.ItemName),
                ("Branch", x => x.BranchName), ("Type", x => x.Type), ("Reference", x => x.Reference), ("Quantity", x => x.Quantity),
                ("Unit cost", x => x.UnitCost), ("Value", x => x.Value), ("Balance", x => x.BalanceQuantity)), "stock-movement.csv") : TypedResults.Ok(rows);
        });
        reports.MapGet("/sales-register", async ([AsParameters] ReportParams p, InventoryReports r, CancellationToken ct) =>
        {
            var rows = await r.SalesRegisterAsync(p.Filter, ct);
            return p.Csv ? File(InventoryReports.Csv(rows, ("Date", x => x.Date), ("Number", x => x.Number), ("Customer", x => x.CustomerName),
                ("Customer tax no.", x => x.CustomerTaxNumber), ("Branch", x => x.BranchName), ("Taxable", x => x.TaxableTotal), ("Tax", x => x.TaxTotal),
                ("Total", x => x.GrandTotal), ("Paid", x => x.AmountPaid), ("On account", x => x.BalanceDue), ("Cost", x => x.CostTotal)), "sales-register.csv")
                : TypedResults.Ok(rows);
        });
        reports.MapGet("/purchase-register", async ([AsParameters] ReportParams p, InventoryReports r, CancellationToken ct) =>
        {
            var rows = await r.PurchaseRegisterAsync(p.Filter, ct);
            return p.Csv ? File(InventoryReports.Csv(rows, ("Date", x => x.Date), ("Number", x => x.Number), ("Supplier", x => x.SupplierName),
                ("Supplier tax no.", x => x.SupplierTaxNumber), ("Supplier invoice", x => x.SupplierInvoiceNumber), ("Branch", x => x.BranchName),
                ("Taxable", x => x.TaxableTotal), ("Tax", x => x.TaxTotal), ("Total", x => x.GrandTotal)), "purchase-register.csv") : TypedResults.Ok(rows);
        });
    }

    private static IResult File(byte[] content, string name) => Results.File(content, "text/csv; charset=utf-8", name);

    internal sealed record StatusRequest(PurchaseOrderStatus Status);

    internal sealed record ItemQueryParams(
        string? Search, Guid? CategoryId, Guid? BrandId, ItemType? Type, bool? Active, StockState? Stock, Guid? BranchId, int? Page, int? PageSize);

    internal sealed record ReportParams(Guid? BranchId, Guid? CategoryId, Guid? ItemId, DateTime? From, DateTime? To, string? Search, string? Format)
    {
        public bool Csv => string.Equals(Format, "csv", StringComparison.OrdinalIgnoreCase);

        public ReportFilter Filter => new(BranchId, CategoryId, ItemId, From, To, Search);
    }
}
