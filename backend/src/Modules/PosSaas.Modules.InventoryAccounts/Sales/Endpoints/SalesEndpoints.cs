// Sales invoices under /api/inventory/sales-invoices (Phase 4B): drafts need sales.invoices.manage, posting
// sales.invoices.post.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.Modules.InventoryAccounts.Sales.Application;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Modules;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;
using P = PosSaas.Modules.InventoryAccounts.InventoryAccountsPermissions;

namespace PosSaas.Modules.InventoryAccounts.Sales.Endpoints;

internal static class SalesEndpoints
{
    public static void MapSalesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var invoices = endpoints.MapGroup("/api/inventory/sales-invoices").WithTags("Sales")
            .RequireAuthorization(AuthPolicies.CompanySelected).RequireModule(InventoryAccountsModule.ModuleKey)
            .RequirePermission(P.SalesManage);

        invoices.MapGet("/", async (string? search, DocumentStatus? status, Guid? customerId, DateTime? from, DateTime? to, int? page, int? pageSize,
            SalesInvoiceService s, CancellationToken ct) => TypedResults.Ok(await s.ListAsync(search, status, customerId, from, to, page ?? 1, pageSize ?? 25, ct)));
        invoices.MapGet("/{id:guid}", async (Guid id, SalesInvoiceService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp());
        invoices.MapPost("/", async (SaveSalesInvoiceRequest r, SalesInvoiceService s, CancellationToken ct) =>
            (await s.CreateAsync(r, ct)).ToCreated(x => $"/api/inventory/sales-invoices/{x.Id}"));
        invoices.MapPut("/{id:guid}", async (Guid id, SaveSalesInvoiceRequest r, SalesInvoiceService s, CancellationToken ct) => (await s.UpdateAsync(id, r, ct)).ToHttp());
        invoices.MapDelete("/{id:guid}", async (Guid id, SalesInvoiceService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp());
        invoices.MapPost("/{id:guid}/post", async (Guid id, PostSalesInvoiceRequest? r, SalesInvoiceService s, CancellationToken ct) =>
            (await s.PostAsync(id, r ?? new PostSalesInvoiceRequest([]), ct)).ToHttp()).RequirePermission(P.SalesPost);
    }
}
