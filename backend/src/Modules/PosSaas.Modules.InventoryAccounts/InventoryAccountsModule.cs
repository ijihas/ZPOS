// Module "inventory-accounts" (Inventory & Accounts, spec 5.12): always enabled for every company; other apps use it for
// products, stock and accounting. Entities and endpoints come in Phases 4 (inventory) and 5 (accounts).
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Modules.InventoryAccounts;

public sealed class InventoryAccountsModule : IModule
{
    public const string ModuleKey = "inventory-accounts";

    public string Key => ModuleKey;

    public void AddServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddPermissions(InventoryAccountsPermissions.Definitions);

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
