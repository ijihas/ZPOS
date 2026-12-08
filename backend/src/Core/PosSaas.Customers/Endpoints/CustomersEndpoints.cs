// HTTP endpoints for customers (spec 5.4), grouped under /api/customers.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.Customers.Application;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Customers.Endpoints;

internal static class CustomersEndpoints
{
    public static IEndpointRouteBuilder MapCustomersEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/customers")
            .WithTags("Customers")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(CustomersModule.ModuleKey)).AllowAnonymous();

        group.MapGet("/", async (string? search, string? tag, int? page, int? pageSize, CustomerService s, CancellationToken ct) =>
                TypedResults.Ok(await s.SearchAsync(search, tag, page ?? 1, pageSize ?? 25, ct)))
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
}
