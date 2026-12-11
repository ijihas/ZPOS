// Module entry point: companies, branches, onboarding, company settings (profile, tax, receipt, numbering, payment
// methods) and platform company administration.
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Endpoints;
using PosSaas.Tenancy.Application;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Numbering;
using PosSaas.SharedKernel.Permissions;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Endpoints;

namespace PosSaas.Tenancy;

public sealed class TenancyModule : IModule
{
    public const string ModuleKey = "tenancy";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(TenancyModule).Assembly);
        services.AddPermissions(TenancyPermissions.Definitions);
        services.AddScoped<OnboardingService>();
        services.AddScoped<CompanyQueries>();
        services.AddScoped<BranchService>();
        services.AddScoped<PlatformCompanyService>();
        services.AddScoped<CompanySettingsService>();
        services.AddScoped<PaymentMethodService>();
        services.AddScoped<TaxService>();
        services.AddSingleton<DocumentTypeCatalog>();
        services.AddScoped<NumberingService>();
        services.AddScoped<IDocumentNumbers>(sp => sp.GetRequiredService<NumberingService>());
        services.AddScoped<VoucherSeriesProvisioner>();
        services.AddScoped<IVoucherNumberAllocator, VoucherNumberAllocator>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapTenancyEndpoints();
        endpoints.MapVoucherSeriesEndpoints();
    }
}
