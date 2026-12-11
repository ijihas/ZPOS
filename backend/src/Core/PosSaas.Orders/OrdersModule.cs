// Module entry point: registers "orders" services, entity configurations and endpoints.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Orders.Endpoints;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Numbering;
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
        // Shared sales documents (spec 5.3), numbered per branch and financial year.
        services.AddDocumentTypes(
            new DocumentTypeDefinition(OrderDocumentTypes.Invoice, "INV"),
            new DocumentTypeDefinition(OrderDocumentTypes.CreditNote, "CN"),
            new DocumentTypeDefinition(OrderDocumentTypes.PaymentReceipt, "RCP"));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapOrdersEndpoints();
}
