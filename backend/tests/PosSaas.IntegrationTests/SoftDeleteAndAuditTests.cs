// BaseEntity behaviour against a real database: CreatedByUserId stamping and soft delete hidden by the global filter.
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Orders.Domain;
using PosSaas.Tenancy.Domain;

namespace PosSaas.IntegrationTests;

public class SoftDeleteAndAuditTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task New_rows_record_the_creating_user()
    {
        var tenant = Guid.CreateVersion7();
        var user = Guid.CreateVersion7();
        var order = new Order { Number = "A-1", Status = "Open" };

        await using (var scope = fixture.ScopeFor(tenant, user))
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(order);
            await db.SaveChangesAsync();
        }

        await using var read = fixture.ScopeFor(tenant);
        var saved = await read.ServiceProvider.GetRequiredService<AppDbContext>().Set<Order>().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(user, saved.CreatedByUserId);
        Assert.False(saved.IsDeleted);
    }

    [Fact]
    public async Task Removing_a_row_soft_deletes_it_and_hides_it_from_queries()
    {
        var tenant = Guid.CreateVersion7();
        var order = new Order { Number = "D-1", Status = "Open" };

        await using (var scope = fixture.ScopeFor(tenant))
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(order);
            await db.SaveChangesAsync();
            db.Remove(order);
            await db.SaveChangesAsync();
        }

        await using var read = fixture.ScopeFor(tenant);
        var db2 = read.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db2.Set<Order>().AnyAsync(o => o.Id == order.Id));

        var raw = await db2.Set<Order>().IgnoreQueryFilters().SingleAsync(o => o.Id == order.Id);
        Assert.True(raw.IsDeleted);
        Assert.NotNull(raw.UpdatedAt);
    }
    [Fact]
    public async Task A_soft_deleted_head_office_does_not_block_a_new_one_but_two_live_ones_are_refused()
    {
        var company = new Company { Name = "HQ Test", Code = $"H-{Guid.NewGuid():N}"[..12], BusinessType = BusinessType.Laundry };
        await using var scope = fixture.ScopeFor(company.Id);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var first = new Branch { Name = "Old HQ", IsHeadOffice = true };
        db.AddRange(company, first);
        await db.SaveChangesAsync();

        db.Remove(first);
        db.Add(new Branch { Name = "New HQ", IsHeadOffice = true });
        await db.SaveChangesAsync();

        db.Add(new Branch { Name = "Second HQ", IsHeadOffice = true });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
