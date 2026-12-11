// Module entry point: plans, company subscriptions and plan limits (implements Tenancy's ICompanySubscriptions).
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Subscriptions.Application;
using PosSaas.Subscriptions.Endpoints;
using PosSaas.Tenancy.Application;

namespace PosSaas.Subscriptions;

public sealed class SubscriptionsModule : IModule
{
    public const string ModuleKey = "subscriptions";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(SubscriptionsModule).Assembly);
        services.AddScoped<SubscriptionService>();
        services.AddScoped<ICompanySubscriptions>(sp => sp.GetRequiredService<SubscriptionService>());
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapSubscriptionEndpoints();
}
