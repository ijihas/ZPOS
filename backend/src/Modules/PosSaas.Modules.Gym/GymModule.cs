// Stub module "gym" (Gym Management): registered so it appears in the catalogue as "Coming soon"; no entities, only /ping.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Modules;

namespace PosSaas.Modules.Gym;

public sealed class GymModule : IModule
{
    public const string ModuleKey = "gym";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapComingSoonPing(ModuleKey, "Gym");
}
