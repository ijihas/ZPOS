// Endpoint for application modules that are registered but not built yet ("Coming soon"): only GET /api/{key}/ping.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace PosSaas.SharedKernel.Modules;

public sealed record ModulePingResponse(string Module, string Availability);

public static class ComingSoonEndpoints
{
    public const string ComingSoon = "ComingSoon";

    /// <summary>
    /// Maps GET /api/{moduleKey}/ping (anonymous). A coming-soon module cannot be enabled, so nothing else is exposed;
    /// the real route group (company + RequireModule guard) is added when the module is built.
    /// </summary>
    public static IEndpointRouteBuilder MapComingSoonPing(this IEndpointRouteBuilder endpoints, string moduleKey, string tag)
    {
        endpoints.MapGet($"/api/{moduleKey}/ping", () => TypedResults.Ok(new ModulePingResponse(moduleKey, ComingSoon)))
            .WithTags(tag)
            .AllowAnonymous();
        return endpoints;
    }
}
