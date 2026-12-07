// EF Core mappings for the module catalogue (seeded) and per-company module state.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.ModuleRegistry.Domain;

namespace PosSaas.ModuleRegistry.Infrastructure;

internal sealed class ModuleDefinitionConfiguration : IEntityTypeConfiguration<ModuleDefinition>
{
    public void Configure(EntityTypeBuilder<ModuleDefinition> builder)
    {
        builder.ToTable("module_definitions", "module_registry");
        builder.HasKey(e => e.Key);
        builder.Property(e => e.Key).HasMaxLength(64);
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.Property(e => e.NameKey).HasMaxLength(128).IsRequired();
        builder.Property(e => e.DescriptionKey).HasMaxLength(128).IsRequired();
        builder.Property(e => e.Icon).HasMaxLength(64).IsRequired();
        builder.Property(e => e.Color).HasMaxLength(16).IsRequired();
        builder.Property(e => e.MinimumPlan).HasConversion<string>().HasMaxLength(16);
        builder.HasData(ModuleCatalogue.All);
    }
}

internal sealed class CompanyModuleConfiguration : IEntityTypeConfiguration<CompanyModule>
{
    public void Configure(EntityTypeBuilder<CompanyModule> builder)
    {
        builder.ToTable("company_modules", "module_registry");
        builder.ConfigureBase();
        builder.Property(e => e.ModuleKey).HasMaxLength(64).IsRequired();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(e => new { e.TenantId, e.ModuleKey }).IsUnique();
        builder.HasOne<ModuleDefinition>().WithMany().HasForeignKey(e => e.ModuleKey).OnDelete(DeleteBehavior.Restrict);
    }
}
