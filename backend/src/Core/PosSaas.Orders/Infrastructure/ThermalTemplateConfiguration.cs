using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Orders.Domain;

namespace PosSaas.Orders.Infrastructure;

internal sealed class ThermalTemplateConfiguration : IEntityTypeConfiguration<ThermalTemplate>
{
    public void Configure(EntityTypeBuilder<ThermalTemplate> builder)
    {
        builder.ToTable("thermal_templates", "orders");
        builder.ConfigureBase();
        builder.Property(entity => entity.Name).HasMaxLength(160).IsRequired();
        builder.Property(entity => entity.TemplateType).HasMaxLength(64).IsRequired();
        builder.Property(entity => entity.PaperWidthMm).IsRequired();
        builder.Property(entity => entity.LayoutJson).HasColumnType("jsonb").IsRequired();
        builder.Property(entity => entity.Version).HasDefaultValue(1).IsRequired();
        builder.Property(entity => entity.Status).HasMaxLength(32).IsRequired();
        builder.HasIndex(entity => new { entity.TenantId, entity.TemplateType });
        builder.HasIndex(entity => new { entity.TenantId, entity.Name });
    }
}
