// Module entry point: registers "sync" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Sync.Endpoints;
using PosSaas.SharedKernel;

namespace PosSaas.Sync;

public sealed class SyncModule : IModule
{
    public const string ModuleKey = "sync";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(SyncModule).Assembly);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapSyncEndpoints();
}
