// Single EF Core context for the modular monolith: tenant + soft-delete query filters, audit stamping; modules contribute configurations by assembly.
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Outbox;
using PosSaas.SharedKernel;

namespace PosSaas.Infrastructure.Persistence;

public sealed class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ITenantContext tenantContext,
    IEnumerable<EntityConfigurationAssembly> configurationAssemblies) : DbContext(options)
{
    /// <summary>Read by the tenant query filter on every query, so it is evaluated per context instance.</summary>
    public Guid CurrentTenantId => tenantContext.TenantId;

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var assembly in configurationAssemblies.Select(c => c.Assembly).Distinct())
        {
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);
        }

        ApplyBaseEntityQueryFilters(modelBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Every BaseEntity gets: e => e.TenantId == this.CurrentTenantId && !e.IsDeleted.</summary>
    private void ApplyBaseEntityQueryFilters(ModelBuilder modelBuilder)
    {
        var tenantIdOfContext = Expression.Property(Expression.Constant(this), nameof(CurrentTenantId));

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;
            if (!typeof(BaseEntity).IsAssignableFrom(clrType) || entityType.BaseType is not null)
            {
                continue;
            }

            var entity = Expression.Parameter(clrType, "e");
            var sameTenant = Expression.Equal(Expression.Property(entity, nameof(BaseEntity.TenantId)), tenantIdOfContext);
            var notDeleted = Expression.Not(Expression.Property(entity, nameof(BaseEntity.IsDeleted)));
            var body = Expression.AndAlso(sameTenant, notDeleted);
            modelBuilder.Entity(clrType).HasQueryFilter(Expression.Lambda(body, entity));
        }
    }

    private void StampEntities()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    if (entry.Entity is BaseEntity owned)
                    {
                        if (owned.TenantId == Guid.Empty) owned.TenantId = tenantContext.TenantId;
                        owned.CreatedByUserId ??= tenantContext.UserId;
                    }
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    break;
                case EntityState.Deleted when entry.Entity is BaseEntity softDeleted:
                    // Company-owned rows are never hard-deleted (spec 9): turn the delete into an update.
                    entry.State = EntityState.Modified;
                    softDeleted.IsDeleted = true;
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
    }
}
