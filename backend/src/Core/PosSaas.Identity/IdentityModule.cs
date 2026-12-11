// Module entry point: users, company memberships, roles and the /api/auth endpoints.
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Identity.Application;
using PosSaas.Identity.Domain;
using PosSaas.Identity.Endpoints;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Application;

namespace PosSaas.Identity;

public sealed class IdentityModule : IModule
{
    public const string ModuleKey = "identity";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(IdentityModule).Assembly);
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddScoped<CompanyAccessService>();
        services.AddScoped<ICompanyMembershipDirectory, CompanyMembershipDirectory>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapIdentityEndpoints();
        endpoints.MapNavigationEndpoints();
    }
}
