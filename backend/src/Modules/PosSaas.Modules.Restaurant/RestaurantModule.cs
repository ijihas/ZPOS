// Stub module "restaurant" (Restaurant POS): registered so it appears in the catalogue as "Coming soon"; no entities, only /ping.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Modules;

namespace PosSaas.Modules.Restaurant;

public sealed class RestaurantModule : IModule
{
    public const string ModuleKey = "restaurant";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapComingSoonPing(ModuleKey, "Restaurant");
}
