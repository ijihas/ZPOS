using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.Inventory.Application;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Inventory.Endpoints;

internal static class InventorySettingsEndpoints
{
    public static IEndpointRouteBuilder MapInventorySettingsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var settings = endpoints.MapGroup("/api/inventory/settings")
            .WithTags("Inventory Settings")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        settings.MapGet("/", async (IInventorySettingsService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAsync(ct)))
            .WithName("GetInventorySettings")
            .WithSummary("Get settings for the selected company")
            .Produces<InventorySettingsResponse>();

        settings.MapGet("/audit", async (IInventorySettingsService service, CancellationToken ct) =>
                TypedResults.Ok(await service.GetAuditHistoryAsync(ct)))
            .WithName("GetInventorySettingsAudit")
            .WithSummary("Get recent settings change history for the selected company")
            .Produces<IReadOnlyList<InventorySettingsAuditResponse>>();

        settings.MapPut("/", async Task<IResult> (
                SaveInventorySettingsRequest request,
                IInventorySettingsService service,
                CancellationToken ct) =>
            {
                try
                {
                    return TypedResults.Ok(await service.SaveAsync(request, ct));
                }
                catch (InventorySettingsValidationException exception)
                {
                    return TypedResults.ValidationProblem(exception.Errors);
                }
                catch (InventorySettingsConflictException exception)
                {
                    return TypedResults.Conflict(new { message = exception.Message });
                }
            })
            .WithName("SaveInventorySettings")
            .WithSummary("Validate and save settings for the selected company")
            .Produces<InventorySettingsResponse>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
