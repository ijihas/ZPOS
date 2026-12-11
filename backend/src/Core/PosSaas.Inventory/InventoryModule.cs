using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Inventory.Application;
using PosSaas.Inventory.Endpoints;
using PosSaas.SharedKernel;

namespace PosSaas.Inventory;

public sealed class InventoryModule : IModule
{
    public const string ModuleKey = "inventory";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(InventoryModule).Assembly);
        services.AddScoped<IInventorySettingsService, InventorySettingsService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapInventorySettingsEndpoints();
}
