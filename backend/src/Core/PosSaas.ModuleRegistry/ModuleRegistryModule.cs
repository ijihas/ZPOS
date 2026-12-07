// Module entry point: application catalogue, per-company activation and the module access check.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Application;
using PosSaas.ModuleRegistry.Endpoints;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Modules;
using PosSaas.Tenancy.Application;

namespace PosSaas.ModuleRegistry;

public sealed class ModuleRegistryModule : IModule
{
    public const string ModuleKey = "module-registry";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(ModuleRegistryModule).Assembly);
        services.AddScoped<ModuleService>();
        services.AddScoped<IModuleAccessChecker, ModuleAccessChecker>();
        services.AddScoped<ICompanyAppStats, CompanyAppStats>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapModuleRegistryEndpoints();
}
