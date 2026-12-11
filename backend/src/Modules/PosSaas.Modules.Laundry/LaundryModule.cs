// Module entry point: registers "laundry" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.Laundry.Endpoints;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Numbering;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Modules.Laundry;

public sealed class LaundryModule : IModule
{
    public const string ModuleKey = "laundry";

    /// <summary>Laundry orders are numbered like LD-BR1-2627-000123 (spec 5.3).</summary>
    public const string OrderDocumentType = "laundry.order";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(LaundryModule).Assembly);
        services.AddPermissions(LaundryPermissions.Definitions);
        services.AddDocumentTypes(new DocumentTypeDefinition(LaundryModule.OrderDocumentType, "LD"));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapLaundryEndpoints();
}
