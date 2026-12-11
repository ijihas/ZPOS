using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Inventory.Domain;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Inventory.Infrastructure;

internal sealed class InventorySettingsConfiguration : IEntityTypeConfiguration<InventorySettings>
{
    public void Configure(EntityTypeBuilder<InventorySettings> builder)
    {
        builder.ToTable("inventory_settings", "inventory");
        builder.ConfigureBase();
        builder.Property(item => item.SettingsJson).HasColumnType("jsonb").IsRequired();
        builder.Property(item => item.Revision).IsConcurrencyToken();
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => item.TenantId).IsUnique().HasDatabaseName("IX_inventory_company_settings_company");
    }
}

internal sealed class InventorySettingsAuditConfiguration : IEntityTypeConfiguration<InventorySettingsAudit>
{
    public void Configure(EntityTypeBuilder<InventorySettingsAudit> builder)
    {
        builder.ToTable("inventory_settings_audit", "inventory");
        builder.ConfigureBase();
        builder.Property(item => item.Action).HasMaxLength(16).IsRequired();
        builder.Property(item => item.BeforeJson).HasColumnType("jsonb");
        builder.Property(item => item.AfterJson).HasColumnType("jsonb").IsRequired();
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.Revision }).IsUnique()
            .HasDatabaseName("IX_inventory_company_settings_audit_revision");
    }
}
