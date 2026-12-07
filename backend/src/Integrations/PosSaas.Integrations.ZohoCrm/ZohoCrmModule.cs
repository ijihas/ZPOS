// Module entry point: registers "zoho-crm" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Integrations.ZohoCrm.Endpoints;
using PosSaas.Customers.Application;
using PosSaas.Integrations.ZohoCrm.Application;
using PosSaas.SharedKernel;

namespace PosSaas.Integrations.ZohoCrm;

public sealed class ZohoCrmModule : IModule
{
    public const string ModuleKey = "zoho-crm";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(ZohoCrmModule).Assembly);
        services.AddScoped<ICrmSync, ZohoCrmSync>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapZohoCrmEndpoints();
}
