using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Taxes.Domain;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Taxes.Infrastructure;

internal sealed class TaxMasterConfiguration : IEntityTypeConfiguration<TaxMaster>
{
    public void Configure(EntityTypeBuilder<TaxMaster> builder)
    {
        builder.ToTable("tax_masters", "taxes");
        builder.ConfigureBase();
        builder.Property(item => item.Code).HasMaxLength(32).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(128).IsRequired();
        builder.Property(item => item.CountryCode).HasMaxLength(2).IsRequired();
        builder.Property(item => item.Type).HasConversion<string>().HasMaxLength(16);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.CountryCode, item.Code })
            .IsUnique().HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_tax_masters_tenant_country_code");
    }
}

internal sealed class TaxRateVersionConfiguration : IEntityTypeConfiguration<TaxRateVersion>
{
    public void Configure(EntityTypeBuilder<TaxRateVersion> builder)
    {
        builder.ToTable("tax_rate_versions", "taxes", table =>
            table.HasCheckConstraint("CK_tax_rate_versions_range", "\"EffectiveTo\" IS NULL OR \"EffectiveTo\" >= \"EffectiveFrom\""));
        builder.ConfigureBase();
        builder.Property(item => item.Rate).HasPrecision(9, 4);
        builder.HasOne(item => item.TaxMaster).WithMany(item => item.RateVersions)
            .HasForeignKey(item => item.TaxMasterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.TaxMasterId, item.EffectiveFrom })
            .IsUnique().HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_tax_rate_versions_tax_start");
    }
}

internal sealed class TaxCategoryConfiguration : IEntityTypeConfiguration<TaxCategory>
{
    public void Configure(EntityTypeBuilder<TaxCategory> builder)
    {
        builder.ToTable("tax_categories", "taxes");
        builder.ConfigureBase();
        builder.Property(item => item.Code).HasMaxLength(32).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(128).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(256);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.Code })
            .IsUnique().HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_tax_categories_tenant_code");
    }
}

internal sealed class TaxCategoryMappingConfiguration : IEntityTypeConfiguration<TaxCategoryMapping>
{
    public void Configure(EntityTypeBuilder<TaxCategoryMapping> builder)
    {
        builder.ToTable("tax_category_mappings", "taxes");
        builder.ConfigureBase();
        builder.HasOne(item => item.TaxMaster).WithMany(item => item.CategoryMappings)
            .HasForeignKey(item => item.TaxMasterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.TaxCategory).WithMany(item => item.TaxMappings)
            .HasForeignKey(item => item.TaxCategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.TaxMasterId, item.TaxCategoryId })
            .IsUnique().HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_tax_category_mappings_unique");
    }
}

internal sealed class TaxCalculationRowConfiguration : IEntityTypeConfiguration<TaxCalculationRow>
{
    public void Configure(EntityTypeBuilder<TaxCalculationRow> builder)
    {
        builder.ToTable("tax_calculation_rows", "taxes", table =>
            table.HasCheckConstraint("CK_tax_calculation_rows_row_number", "\"RowNumber\" > 0"));
        builder.ConfigureBase();
        builder.Property(item => item.ComponentName).HasMaxLength(64).IsRequired();
        builder.Property(item => item.Type).HasConversion<string>().HasMaxLength(24);
        builder.Property(item => item.LegacyAccountCode).HasColumnName("AccountCode").HasMaxLength(64);
        builder.Property(item => item.Percentage).HasPrecision(9, 4);
        builder.Property(item => item.CalculationBase).HasConversion<string>().HasMaxLength(24);
        builder.HasOne(item => item.TaxRateVersion).WithMany(item => item.CalculationRows)
            .HasForeignKey(item => item.TaxRateVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.LedgerAccount).WithMany()
            .HasForeignKey(item => new { item.LedgerAccountId, item.TenantId })
            .HasPrincipalKey(item => new { item.Id, item.TenantId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.TaxRateVersionId, item.RowNumber })
            .IsUnique().HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_tax_calculation_rows_version_row");
    }
}
