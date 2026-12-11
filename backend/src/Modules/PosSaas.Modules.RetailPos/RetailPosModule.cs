// Stub module "retail-pos" (Retail POS: supermarket/retail checkout on top of Inventory & Accounts): registered so it
// appears in the catalogue as "Coming soon"; no entities, only /ping.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Modules;

namespace PosSaas.Modules.RetailPos;

public sealed class RetailPosModule : IModule
{
    public const string ModuleKey = "retail-pos";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapComingSoonPing(ModuleKey, "Retail POS");
}
