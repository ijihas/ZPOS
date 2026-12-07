// HTTP endpoints for the "sync" module, grouped under /api/sync.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Sync.Endpoints;

internal static class SyncEndpoints
{
    public static IEndpointRouteBuilder MapSyncEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/sync")
            .WithTags("Sync")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/ping", () => TypedResults.Ok(SyncModule.ModuleKey)).AllowAnonymous();

        return endpoints;
    }
}
