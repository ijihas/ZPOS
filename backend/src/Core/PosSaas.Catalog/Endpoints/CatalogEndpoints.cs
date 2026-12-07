// HTTP endpoints for the "catalog" module, grouped under /api/catalog.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Catalog.Endpoints;

internal static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/catalog")
            .WithTags("Catalog")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(CatalogModule.ModuleKey)).AllowAnonymous();

        return endpoints;
    }
}
