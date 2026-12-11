// HTTP endpoints for the "orders" module, grouped under /api/orders.
using System.Text.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Orders.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Security;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Search;

namespace PosSaas.Orders.Endpoints;

internal static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/orders")
            .WithTags("Orders")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(OrdersModule.ModuleKey)).AllowAnonymous();
        group.MapGet("/search", async (
            AppDbContext db,
            ITenantContext context,
            ClaimsPrincipal user,
            string? q = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default) =>
        {
            if (!user.HasClaim(PermissionAttribute.ClaimType, "*") && !user.HasClaim(PermissionAttribute.ClaimType, "orders.view"))
                return Results.Forbid();
            if (page < 1 || pageSize is < 1 or > 50 || q is { Length: > 100 })
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = ["Use a query up to 100 characters and page size between 1 and 50."] });
            if (string.IsNullOrWhiteSpace(q)) return Results.Ok(new SearchPageResponse<SearchRecordResponse>([], page, pageSize, false));

            var query = q.Trim();
            var matches = db.Set<Order>().AsNoTracking()
                .Where(order => order.Number.ToLower().Contains(query.ToLower())
                    && (context.BranchId == null || order.BranchId == context.BranchId))
                .OrderByDescending(order => order.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize + 1)
                .Select(order => new SearchRecordResponse(
                    order.Id,
                    order.Number,
                    $"{order.Status} · {order.Total}",
                    "Sales",
                    "Transactions > Sales Invoice",
                    "/sales/invoices",
                    "file-text"));
            var rows = await matches.ToListAsync(ct);
            var hasMore = rows.Count > pageSize;
            if (hasMore) rows.RemoveAt(rows.Count - 1);
            return Results.Ok(new SearchPageResponse<SearchRecordResponse>(rows, page, pageSize, hasMore));
        });
        group.MapGet("/thermal-templates", async (AppDbContext db, CancellationToken cancellationToken) =>
        {
            var templates = await db.Set<ThermalTemplate>()
                .AsNoTracking()
                .OrderByDescending(template => template.IsDefault)
                .ThenBy(template => template.Name)
                .Select(template => new ThermalTemplateResponse(
                    template.Id,
                    template.Name,
                    template.TemplateType,
                    template.PaperWidthMm,
                    template.LayoutJson,
                    template.Version,
                    template.IsDefault,
                    template.Status))
                .ToListAsync(cancellationToken);

            return TypedResults.Ok(templates);
        });
        group.MapPut("/thermal-templates/{id:guid}", async (
            Guid id,
            ThermalTemplateRequest request,
            AppDbContext db,
            CancellationToken cancellationToken) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160)
                errors["name"] = ["Name is required and must be 160 characters or fewer."];
            if (string.IsNullOrWhiteSpace(request.TemplateType) || request.TemplateType.Trim().Length > 64)
                errors["templateType"] = ["Template type is required and must be 64 characters or fewer."];
            if (request.PaperWidthMm is < 40 or > 120)
                errors["paperWidthMm"] = ["Paper width must be between 40 and 120 mm."];
            if (string.IsNullOrWhiteSpace(request.LayoutJson) || request.LayoutJson.Length > 1_000_000)
                errors["layoutJson"] = ["Layout JSON is required and must be 1 MB or smaller."];
            else
            {
                try { using var document = JsonDocument.Parse(request.LayoutJson); }
                catch (JsonException) { errors["layoutJson"] = ["Layout JSON must be valid JSON."]; }
            }
            if (errors.Count > 0) return Results.ValidationProblem(errors);

            var template = await db.Set<ThermalTemplate>().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (template is null)
            {
                template = new ThermalTemplate { Id = id };
                db.Add(template);
            }
            if (request.IsDefault)
            {
                var existingDefaults = await db.Set<ThermalTemplate>()
                    .Where(item => item.TemplateType == request.TemplateType && item.IsDefault && item.Id != id)
                    .ToListAsync(cancellationToken);
                foreach (var existing in existingDefaults) existing.IsDefault = false;
            }

            template.Name = request.Name.Trim();
            template.TemplateType = request.TemplateType.Trim();
            template.PaperWidthMm = request.PaperWidthMm;
            template.LayoutJson = request.LayoutJson;
            template.Version = Math.Max(1, request.Version);
            template.IsDefault = request.IsDefault;
            template.Status = string.IsNullOrWhiteSpace(request.Status) ? "Active" : request.Status.Trim();
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new ThermalTemplateResponse(
                template.Id,
                template.Name,
                template.TemplateType,
                template.PaperWidthMm,
                template.LayoutJson,
                template.Version,
                template.IsDefault,
                template.Status));
        });
        group.MapDelete("/thermal-templates/{id:guid}", async (Guid id, AppDbContext db, CancellationToken cancellationToken) =>
        {
            var template = await db.Set<ThermalTemplate>().FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
            if (template is null) return Results.NotFound();
            db.Remove(template);
            await db.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        });

        return endpoints;
    }

    public sealed record ThermalTemplateRequest(
        string Name,
        string TemplateType,
        int PaperWidthMm,
        string LayoutJson,
        int Version,
        bool IsDefault,
        string Status);

    public sealed record ThermalTemplateResponse(
        Guid Id,
        string Name,
        string TemplateType,
        int PaperWidthMm,
        string LayoutJson,
        int Version,
        bool IsDefault,
        string Status);
}
