// Module endpoints under /api/modules: catalogue with status and plan inclusion, enable, disable.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.ModuleRegistry.Application;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;

namespace PosSaas.ModuleRegistry.Endpoints;

internal static class ModuleRegistryEndpoints
{
    public static IEndpointRouteBuilder MapModuleRegistryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // Signed in, no company needed: the launcher shows the apps before the first company exists.
        endpoints.MapGet("/api/modules/catalogue", async (ModuleService modules, CancellationToken ct) => TypedResults.Ok(await modules.CatalogueAsync(ct)))
            .WithTags("Modules")
            .RequireAuthorization();

        var group = endpoints.MapGroup("/api/modules")
            .WithTags("Modules")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/", async (ModuleService modules, CancellationToken ct) => TypedResults.Ok(await modules.ListAsync(ct)));

        group.MapPost("/{key}/enable", async (string key, ModuleService modules, CancellationToken ct) =>
                (await modules.EnableAsync(key, ct)).ToHttp())
            .RequirePermission(ModuleRegistryPermissions.ModulesManage);

        group.MapPost("/{key}/disable", async (string key, ModuleService modules, CancellationToken ct) =>
                (await modules.DisableAsync(key, ct)).ToHttp())
            .RequirePermission(ModuleRegistryPermissions.ModulesManage);

        return endpoints;
    }
}
