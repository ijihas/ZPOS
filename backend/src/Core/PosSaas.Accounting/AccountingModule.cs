using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Accounting.Application;
using PosSaas.Accounting.Endpoints;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;

namespace PosSaas.Accounting;

public sealed class AccountingModule : IModule
{
    public const string ModuleKey = "accounting";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddEntityConfigurationsFrom(typeof(AccountingModule).Assembly);
        services.AddScoped<LedgerAccountService>();
        services.AddScoped<ILedgerAccountService>(provider => provider.GetRequiredService<LedgerAccountService>());
        services.AddScoped<ILedgerAccountLookup>(provider => provider.GetRequiredService<LedgerAccountService>());
        services.AddScoped<IJournalService, JournalService>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAccountingEndpoints();
}
