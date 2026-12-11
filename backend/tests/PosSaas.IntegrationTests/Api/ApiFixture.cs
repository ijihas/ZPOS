// One migrated Postgres container plus a real API host, shared by the HTTP test classes of the "api" collection.
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PosSaas.IntegrationTests.Api;

public sealed class ApiFixture : IAsyncLifetime
{
    public const string AdminEmail = "admin@tests.local";
    public const string AdminPassword = "Admin@12345";
    public const string DemoPassword = "Demo@12345";

    private readonly PostgresFixture _database = new();
    private readonly List<WebApplicationFactory<Program>> _factories = [];

    /// <summary>Host with the platform admin seeded, no demo data and a rate limit high enough not to interfere.</summary>
    public WebApplicationFactory<Program> Factory { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        // Migrate before any host starts: the seeder runs at startup.
        await _database.InitializeAsync();
        Factory = CreateFactory();
    }

    /// <summary>Cookies are not handled automatically: tests send the refresh cookie explicitly (see ApiClient).</summary>
    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    /// <summary>Another host on the same database; <paramref name="overrides"/> replace the default test settings.</summary>
    public WebApplicationFactory<Program> CreateFactory(IReadOnlyDictionary<string, string?>? overrides = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Db"] = _database.ConnectionString,
            ["Seed:Enabled"] = "true",
            ["Seed:DemoData"] = "false",
            ["Seed:PlatformAdmin:Email"] = AdminEmail,
            ["Seed:PlatformAdmin:Password"] = AdminPassword,
            ["Seed:DemoPassword"] = DemoPassword,
            ["RateLimiting:Auth:PermitLimit"] = "100000",
        };
        foreach (var (key, value) in overrides ?? new Dictionary<string, string?>()) settings[key] = value;

        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            foreach (var (key, value) in settings) host.UseSetting(key, value);
        });
        _factories.Add(factory);
        return factory;
    }

    public async Task DisposeAsync()
    {
        foreach (var factory in _factories) await factory.DisposeAsync();
        await _database.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
