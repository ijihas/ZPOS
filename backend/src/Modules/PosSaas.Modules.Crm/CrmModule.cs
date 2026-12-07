// Stub module "crm" (CRM): registered so it appears in the catalogue as "Coming soon"; no entities, only /ping.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Modules;

namespace PosSaas.Modules.Crm;

public sealed class CrmModule : IModule
{
    public const string ModuleKey = "crm";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapComingSoonPing(ModuleKey, "Crm");
}
