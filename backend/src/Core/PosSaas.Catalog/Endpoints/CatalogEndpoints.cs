// HTTP endpoints for the "catalog" module, grouped under /api/catalog.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PosSaas.Catalog.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Search;
using PosSaas.SharedKernel.Security;
using System.Security.Claims;

namespace PosSaas.Catalog.Endpoints;

internal static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/catalog")
            .WithTags("Catalog")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(CatalogModule.ModuleKey)).AllowAnonymous();
        group.MapGet("/search", async (
            AppDbContext db,
            ClaimsPrincipal user,
            string? q = null,
            int page = 1,
            int pageSize = 10,
            CancellationToken ct = default) =>
        {
            if (!HasViewPermission(user)) return Results.Forbid();
            if (page < 1 || pageSize is < 1 or > 50 || q is { Length: > 100 })
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["query"] = ["Use a query up to 100 characters and page size between 1 and 50."] });
            if (string.IsNullOrWhiteSpace(q)) return Results.Ok(new SearchPageResponse<SearchRecordResponse>([], page, pageSize, false));

            var query = q.Trim();
            var matches = db.Set<Product>().AsNoTracking()
                .Where(product => product.Name.ToLower().Contains(query.ToLower()) || (product.Sku != null && product.Sku.ToLower().Contains(query.ToLower())))
                .OrderBy(product => product.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize + 1)
                .Select(product => new SearchRecordResponse(
                    product.Id,
                    product.Name,
                    product.Sku ?? "Product",
                    "Catalog",
                    "Masters > Product",
                    "/catalog",
                    "boxes"));
            var rows = await matches.ToListAsync(ct);
            var hasMore = rows.Count > pageSize;
            if (hasMore) rows.RemoveAt(rows.Count - 1);
            return Results.Ok(new SearchPageResponse<SearchRecordResponse>(rows, page, pageSize, hasMore));
        });

        return endpoints;
    }

    private static bool HasViewPermission(ClaimsPrincipal user) =>
        user.HasClaim(PermissionAttribute.ClaimType, "*")
        || user.HasClaim(PermissionAttribute.ClaimType, "catalog.product.view");
}
