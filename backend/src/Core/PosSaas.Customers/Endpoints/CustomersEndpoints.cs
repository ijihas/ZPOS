// HTTP endpoints for customers (spec 5.4), grouped under /api/customers.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.Customers.Application;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Localization;
using PosSaas.SharedKernel.Permissions;
using Microsoft.EntityFrameworkCore;
using PosSaas.Customers.Domain;
using PosSaas.Infrastructure.Persistence;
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

        group.MapGet("/summary", async (CustomerService s, CancellationToken ct) => TypedResults.Ok(await s.SummaryAsync(ct)))
            .RequirePermission(CustomersPermissions.View);
        group.MapPost("/import", async (ImportCustomersRequest r, CustomerService s, IMessageLocalizer messages, CancellationToken ct) =>
                (await s.ImportAsync(r, messages.Translate, ct)).ToHttp())
            .RequirePermission(CustomersPermissions.Manage);
        group.MapGet("/", async (string? search, string? tag, int? page, int? pageSize, CustomerType? type, bool? active, CustomerService s, CancellationToken ct) =>
                TypedResults.Ok(await s.SearchAsync(search, tag, page ?? 1, pageSize ?? 25, ct, type, active)))
            .RequirePermission(CustomersPermissions.View);
        group.MapGet("/lookup", async (string phone, CustomerService s, CancellationToken ct) => (await s.LookupByPhoneAsync(phone, ct)).ToHttp())
            .RequirePermission(CustomersPermissions.View);
        group.MapGet("/tags", async (CustomerService s, CancellationToken ct) => TypedResults.Ok(await s.TagsAsync(ct)))
            .RequirePermission(CustomersPermissions.View);
        group.MapGet("/{id:guid}", async (Guid id, CustomerService s, CancellationToken ct) => (await s.GetAsync(id, ct)).ToHttp())
            .RequirePermission(CustomersPermissions.View);
        group.MapGet("/{id:guid}/credit", async (Guid id, ICustomerLedger ledger, CancellationToken ct) =>
                await ledger.GetCreditAsync(id, ct) is { } credit ? Results.Ok(credit) : CustomerLedger.CustomerNotFound.ToProblem())
            .RequirePermission(CustomersPermissions.View);

        group.MapPost("/", async (SaveCustomerRequest r, CustomerService s, CancellationToken ct) =>
                (await s.CreateAsync(r, ct)).ToCreated(c => $"/api/customers/{c.Id}"))
            .RequirePermission(CustomersPermissions.Manage);
        group.MapPut("/{id:guid}", async (Guid id, SaveCustomerRequest r, CustomerService s, CancellationToken ct) => (await s.UpdateAsync(id, r, ct)).ToHttp())
            .RequirePermission(CustomersPermissions.Manage);
        group.MapPut("/{id:guid}/credit-limit", async (Guid id, UpdateCreditLimitRequest r, CustomerService s, CancellationToken ct) =>
                (await s.UpdateCreditLimitAsync(id, r, ct)).ToHttp())
            .RequirePermission(CustomersPermissions.CreditLimit);
        group.MapDelete("/{id:guid}", async (Guid id, CustomerService s, CancellationToken ct) => (await s.DeleteAsync(id, ct)).ToHttp())
            .RequirePermission(CustomersPermissions.Manage);

        return endpoints;
    }

    private static bool HasViewPermission(ClaimsPrincipal user) =>
        user.HasClaim(PermissionClaims.ClaimType, "*")
        || user.HasClaim(PermissionClaims.ClaimType, "customers.view");
}
