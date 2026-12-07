// Enabling modules for a company against a real database: Laundry enables, coming-soon modules are refused.
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.ModuleRegistry.Application;
using PosSaas.ModuleRegistry.Domain;
using PosSaas.SharedKernel.Modules;
using PosSaas.Tenancy.Domain;

namespace PosSaas.IntegrationTests;

public class ModuleActivationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Laundry_needs_inventory_and_accounts_and_coming_soon_modules_are_refused()
    {
        var company = new Company { Name = "Test Laundry", Code = $"T-{Guid.NewGuid():N}"[..12] };
        await using (var setup = fixture.ScopeFor(company.Id))
        {
            var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(company);
            await db.SaveChangesAsync();
        }

        await using var scope = fixture.ScopeFor(company.Id, userId: Guid.CreateVersion7());
        var modules = scope.ServiceProvider.GetRequiredService<ModuleService>();
        var access = scope.ServiceProvider.GetRequiredService<IModuleAccessChecker>();

        var refused = await modules.EnableAsync(ModuleCatalogue.Restaurant, CancellationToken.None);
        Assert.Equal("module.coming_soon", refused.Error.Code);
        Assert.False(await access.IsActiveAsync(ModuleCatalogue.Restaurant));

        Assert.Equal("module.requires", (await modules.EnableAsync(ModuleCatalogue.Laundry, CancellationToken.None)).Error.Code);
        Assert.True((await modules.EnableAsync(ModuleCatalogue.InventoryAccounts, CancellationToken.None)).IsSuccess);
        Assert.True((await modules.EnableAsync(ModuleCatalogue.Laundry, CancellationToken.None)).IsSuccess);
        Assert.True(await access.IsActiveAsync(ModuleCatalogue.Laundry));

        var list = await modules.ListAsync(CancellationToken.None);
        Assert.Equal(8, list.Count);
        Assert.True(list.Single(m => m.Key == ModuleCatalogue.InventoryAccounts).IsAlwaysOn);
        var laundry = list.Single(m => m.Key == ModuleCatalogue.Laundry);
        Assert.Equal(ModuleStatus.Active, laundry.Status);
        Assert.False(laundry.IsComingSoon);
        Assert.All(list.Where(m => m.Key is not (ModuleCatalogue.Laundry or ModuleCatalogue.InventoryAccounts)), m =>
        {
            Assert.True(m.IsComingSoon);
            Assert.Equal(ModuleStatus.NotEnabled, m.Status);
        });
    }
}
