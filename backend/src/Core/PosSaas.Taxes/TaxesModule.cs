using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.SharedKernel;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Taxes.Application;
using PosSaas.Taxes.Endpoints;

namespace PosSaas.Taxes;

public sealed class TaxesModule : IModule
{
    public const string ModuleKey = "taxes";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(TaxesModule).Assembly);
        services.AddScoped<ITaxMasterService, TaxMasterService>();
        services.AddSingleton<ITaxCalculationEngine, TaxCalculationEngine>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapTaxEndpoints();
}
