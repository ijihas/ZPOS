// HTTP endpoints for the "laundry" module, grouped under /api/laundry (403 unless the app is Active for the company).
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel.Modules;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Modules.Laundry.Endpoints;

internal static class LaundryEndpoints
{
    public static IEndpointRouteBuilder MapLaundryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/laundry")
            .WithTags("Laundry")
            .RequireAuthorization(AuthPolicies.CompanySelected)
            .RequireModule(LaundryModule.ModuleKey);

        group.MapGet("/ping", () => TypedResults.Ok(LaundryModule.ModuleKey));

        return endpoints;
    }
}
