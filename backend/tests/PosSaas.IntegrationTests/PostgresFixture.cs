// Starts a throwaway PostgreSQL 17 container and applies all EF Core migrations once per test run.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Api;
using PosSaas.Infrastructure;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Tenancy;
using Testcontainers.PostgreSql;

namespace PosSaas.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public IServiceProvider Services { get; private set; } = default!;

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Db"] = _container.GetConnectionString(),
            })
            .Build();

        var services = new ServiceCollection().AddLogging();
        services.AddInfrastructure(configuration);
        foreach (var module in ModuleCatalog.All())
        {
            module.AddServices(services, configuration);
        }
        Services = services.BuildServiceProvider();

        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }

    /// <summary>Creates a scope whose AppDbContext is bound to the given company (and optionally user).</summary>
    public AsyncServiceScope ScopeFor(Guid companyId, Guid? userId = null)
    {
        var scope = Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TenantContext>();
        context.SetCompany(companyId, branchId: null);
        if (userId is { } id) context.SetUser(id);
        return scope;
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}
