// Module entry point: registers "laundry" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.Laundry.Endpoints;
using PosSaas.SharedKernel;

namespace PosSaas.Modules.Laundry;

public sealed class LaundryModule : IModule
{
    public const string ModuleKey = "laundry";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(LaundryModule).Assembly);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapLaundryEndpoints();
}
