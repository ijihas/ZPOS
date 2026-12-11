// Module entry point: users, sign-in and tokens, company memberships, staff, roles and permissions.
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Identity.Application;
using PosSaas.Identity.Domain;
using PosSaas.Identity.Endpoints;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Permissions;
using PosSaas.Tenancy.Application;

namespace PosSaas.Identity;

public sealed class IdentityModule : IModule
{
    public const string ModuleKey = "identity";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(IdentityModule).Assembly);
        services.AddPermissions(IdentityPermissions.Definitions);
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<PermissionCatalog>();
        services.AddScoped<CompanyAccessService>();
        services.AddScoped<PosSaas.SharedKernel.Pricing.IUserDiscountLimit, UserDiscountLimit>();
        services.AddScoped<TokenIssuer>();
        services.AddScoped<AuthService>();
        services.AddScoped<PasswordResetService>();
        services.AddScoped<StaffService>();
        services.AddScoped<RoleService>();
        services.AddScoped<ICompanyMembershipDirectory, CompanyMembershipDirectory>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICompanySessionIssuer, CompanySessionIssuer>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapIdentityEndpoints();
        endpoints.MapNavigationEndpoints();
    }
}
