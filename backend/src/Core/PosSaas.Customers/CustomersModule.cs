// Module entry point: registers "customers" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Customers.Endpoints;
using PosSaas.SharedKernel;

namespace PosSaas.Customers;

public sealed class CustomersModule : IModule
{
    public const string ModuleKey = "customers";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(CustomersModule).Assembly);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapCustomersEndpoints();
}
