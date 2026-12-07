// Contract every core, shop and integration module implements so the host can plug it in.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace PosSaas.SharedKernel;

public interface IModule
{
    /// <summary>Stable, URL-safe module key, e.g. "orders", "laundry", "zoho-crm".</summary>
    string Key { get; }

    void AddServices(IServiceCollection services, IConfiguration configuration);

    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
