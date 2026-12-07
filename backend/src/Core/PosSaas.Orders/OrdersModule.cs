// Module entry point: registers "orders" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Orders.Endpoints;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Orders;

public sealed class OrdersModule : IModule
{
    public const string ModuleKey = "orders";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(OrdersModule).Assembly);
        services.AddPermissions(OrdersPermissions.Definitions);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapOrdersEndpoints();
}
