// HTTP endpoints for the "customers" module, grouped under /api/customers.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PosSaas.Customers.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Search;
using PosSaas.SharedKernel.Security;
using System.Security.Claims;

namespace PosSaas.Customers.Endpoints;

internal static class CustomersEndpoints
{
    public static IEndpointRouteBuilder MapCustomersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(CustomersModule.ModuleKey)).AllowAnonymous();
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
            var matches = db.Set<Customer>().AsNoTracking()
                .Where(customer => customer.Name.ToLower().Contains(query.ToLower())
                    || (customer.Phone != null && customer.Phone.ToLower().Contains(query.ToLower()))
                    || (customer.Email != null && customer.Email.ToLower().Contains(query.ToLower())))
                .OrderBy(customer => customer.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize + 1)
                .Select(customer => new SearchRecordResponse(
                    customer.Id,
                    customer.Name,
                    customer.Phone ?? customer.Email ?? "Customer",
                    "Customers",
                    "Masters > Customer",
                    "/customers",
                    "users"));
            var rows = await matches.ToListAsync(ct);
            var hasMore = rows.Count > pageSize;
            if (hasMore) rows.RemoveAt(rows.Count - 1);
            return Results.Ok(new SearchPageResponse<SearchRecordResponse>(rows, page, pageSize, hasMore));
        });

        return endpoints;
    }

    private static bool HasViewPermission(ClaimsPrincipal user) =>
        user.HasClaim(PermissionAttribute.ClaimType, "*")
        || user.HasClaim(PermissionAttribute.ClaimType, "customers.view");
}
