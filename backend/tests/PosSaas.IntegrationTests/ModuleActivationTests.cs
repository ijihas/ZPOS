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
    public async Task Laundry_can_be_enabled_and_coming_soon_modules_are_refused()
    {
        var company = new Company { Name = "Test Laundry", Code = $"T-{Guid.NewGuid():N}"[..12], BusinessType = BusinessType.Laundry };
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

        Assert.True((await modules.EnableAsync(ModuleCatalogue.Laundry, CancellationToken.None)).IsSuccess);
        Assert.True(await access.IsActiveAsync(ModuleCatalogue.Laundry));

        var list = await modules.ListAsync(CancellationToken.None);
        Assert.Equal(7, list.Count);
        var laundry = list.Single(m => m.Key == ModuleCatalogue.Laundry);
        Assert.Equal(ModuleStatus.Active, laundry.Status);
        Assert.False(laundry.IsComingSoon);
        Assert.All(list.Where(m => m.Key != ModuleCatalogue.Laundry), m =>
        {
            Assert.True(m.IsComingSoon);
            Assert.Equal(ModuleStatus.NotEnabled, m.Status);
        });
    }
}
