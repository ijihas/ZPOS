// Endpoint filter returning 403 when the module is not Active for the current company.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace PosSaas.SharedKernel.Modules;

public sealed class ModuleInstalledFilter(string moduleKey) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var checker = context.HttpContext.RequestServices.GetRequiredService<IModuleAccessChecker>();

        if (!await checker.IsActiveAsync(moduleKey, context.HttpContext.RequestAborted))
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Module not enabled",
                detail: $"The '{moduleKey}' application is not enabled for this company.",
                extensions: new Dictionary<string, object?> { ["code"] = "module.not_enabled", ["module"] = moduleKey });
        }

        return await next(context);
    }
}

public static class ModuleInstalledFilterExtensions
{
    /// <summary>Restricts every endpoint in the group to companies that have <paramref name="moduleKey"/> Active.</summary>
    public static RouteGroupBuilder RequireModule(this RouteGroupBuilder group, string moduleKey)
    {
        group.AddEndpointFilter(new ModuleInstalledFilter(moduleKey));
        return group;
    }
}
