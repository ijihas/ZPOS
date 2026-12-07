// Verifies the global TenantId query filter and SaveChanges stamping against a real database.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Orders.Domain;

namespace PosSaas.IntegrationTests;

public class TenantIsolationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Queries_only_return_rows_of_the_current_tenant()
    {
        var tenantA = Guid.CreateVersion7();
        var tenantB = Guid.CreateVersion7();

        foreach (var tenant in new[] { tenantA, tenantB })
        {
            await using var scope = fixture.ScopeFor(tenant);
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(new Order { Number = $"T-{tenant:N}"[..10], Status = "Open" });
            await db.SaveChangesAsync();
        }

        await using var readScope = fixture.ScopeFor(tenantA);
        var orders = await readScope.ServiceProvider.GetRequiredService<AppDbContext>().Set<Order>().ToListAsync();

        var order = Assert.Single(orders);
        Assert.Equal(tenantA, order.TenantId);
        Assert.NotEqual(default, order.CreatedAt);
    }
}
