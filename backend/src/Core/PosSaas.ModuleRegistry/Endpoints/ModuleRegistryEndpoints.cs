// Module endpoints under /api/modules: catalogue with status, enable, disable.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.ModuleRegistry.Application;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Security;

namespace PosSaas.ModuleRegistry.Endpoints;

internal static class ModuleRegistryEndpoints
{
    public static IEndpointRouteBuilder MapModuleRegistryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/modules")
            .WithTags("Modules")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/", async (ModuleService modules, CancellationToken ct) => TypedResults.Ok(await modules.ListAsync(ct)));

        group.MapPost("/{key}/enable", async (string key, ModuleService modules, CancellationToken ct) =>
            ToHttp(await modules.EnableAsync(key, ct)));

        group.MapPost("/{key}/disable", async (string key, ModuleService modules, CancellationToken ct) =>
            ToHttp(await modules.DisableAsync(key, ct)));

        return endpoints;
    }

    private static IResult ToHttp(Result result) => result.IsSuccess
        ? TypedResults.NoContent()
        : TypedResults.Problem(
            statusCode: result.Error == ModuleService.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict,
            title: result.Error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
}
