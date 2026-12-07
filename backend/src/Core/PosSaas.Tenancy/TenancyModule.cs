// Module entry point: companies and branches (the tenant concept), mapped under /api/companies.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Endpoints;
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy;

public sealed class TenancyModule : IModule
{
    public const string ModuleKey = "tenancy";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(TenancyModule).Assembly);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapTenancyEndpoints();
}
