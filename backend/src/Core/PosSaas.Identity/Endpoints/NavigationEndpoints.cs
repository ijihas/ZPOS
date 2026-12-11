using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.Identity.Application;

namespace PosSaas.Identity.Endpoints;

internal static class NavigationEndpoints
{
    public static IEndpointRouteBuilder MapNavigationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/navigation").WithTags("Navigation");

        group.MapGet("/screens", (ClaimsPrincipal user) =>
            Results.Ok(NavigationScreenCatalog.All.Where(screen =>
                user.Identity?.IsAuthenticated != true || NavigationScreenCatalog.CanAccess(screen, user))))
            .AllowAnonymous();

        return endpoints;
    }
}
