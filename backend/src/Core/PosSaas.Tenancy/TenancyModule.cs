// Module entry point: companies and branches (the tenant concept), mapped under /api/companies.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Endpoints;
using PosSaas.Tenancy.Application;
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy;

public sealed class TenancyModule : IModule
{
    public const string ModuleKey = "tenancy";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(TenancyModule).Assembly);
        services.AddScoped<VoucherSeriesProvisioner>();
        services.AddScoped<IVoucherNumberAllocator, VoucherNumberAllocator>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapTenancyEndpoints();
        endpoints.MapVoucherSeriesEndpoints();
    }
}
