// Endpoints: GET /api/subscription (current company, read-only), /api/admin/plans and plan assignment.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Security;
using PosSaas.Subscriptions.Application;

namespace PosSaas.Subscriptions.Endpoints;

internal static class SubscriptionEndpoints
{
    public static IEndpointRouteBuilder MapSubscriptionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/subscription", async (SubscriptionService service, CancellationToken ct) =>
                (await service.GetCurrentAsync(ct)).ToHttp())
            .WithTags("Subscription")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        var admin = endpoints.MapGroup("/api/admin").WithTags("Platform admin").RequireAuthorization(AuthPolicies.PlatformAdmin);
        admin.MapGet("/plans", async (SubscriptionService service, CancellationToken ct) => TypedResults.Ok(await service.ListPlansAsync(ct)));
        admin.MapPut("/companies/{id:guid}/subscription", async (Guid id, AssignPlanRequest request, SubscriptionService service, CancellationToken ct) =>
            (await service.AssignAsync(id, request, ct)).ToHttp());

        return endpoints;
    }
}
