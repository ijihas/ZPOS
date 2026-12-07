// Module entry point: registers "catalog" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Catalog.Endpoints;
using PosSaas.SharedKernel;

namespace PosSaas.Catalog;

public sealed class CatalogModule : IModule
{
    public const string ModuleKey = "catalog";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(CatalogModule).Assembly);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapCatalogEndpoints();
}
