// Shared column setup for Entity/BaseEntity; module configurations call these from their Configure method.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.SharedKernel;

namespace PosSaas.Infrastructure.Persistence.Configurations;

public static class BaseEntityConfiguration
{
    /// <summary>Global (not company-scoped) entity: key only.</summary>
    public static EntityTypeBuilder<T> ConfigureEntity<T>(this EntityTypeBuilder<T> builder) where T : Entity
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        return builder;
    }

    /// <summary>Company-scoped entity: key, required indexed TenantId (CompanyId), audit user and soft-delete flag.</summary>
    public static EntityTypeBuilder<T> ConfigureBase<T>(this EntityTypeBuilder<T> builder) where T : BaseEntity
    {
        builder.ConfigureEntity();
        builder.Property(e => e.TenantId).IsRequired();
        builder.HasIndex(e => e.TenantId);
        return builder;
    }
}
