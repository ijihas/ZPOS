// HTTP endpoints for the "zoho-crm" module, grouped under /api/zoho-crm.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Integrations.ZohoCrm.Endpoints;

internal static class ZohoCrmEndpoints
{
    public static IEndpointRouteBuilder MapZohoCrmEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/zoho-crm")
            .WithTags("ZohoCrm")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(ZohoCrmModule.ModuleKey)).AllowAnonymous();

        return endpoints;
    }
}
