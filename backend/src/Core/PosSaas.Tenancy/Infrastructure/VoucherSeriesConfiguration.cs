using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Infrastructure;

internal sealed class VoucherSeriesConfiguration : IEntityTypeConfiguration<VoucherSeries>
{
    public void Configure(EntityTypeBuilder<VoucherSeries> builder)
    {
        builder.ToTable("voucher_series", "tenancy");
        builder.ConfigureBase();
        builder.Property(item => item.VoucherType).HasConversion<string>().HasMaxLength(48).IsRequired();
        builder.Property(item => item.SeriesName).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Prefix).HasMaxLength(24).IsRequired();
        builder.Property(item => item.Suffix).HasMaxLength(24);
        builder.Property(item => item.StartingNumber).IsRequired();
        builder.Property(item => item.CurrentNumber).IsRequired();
        builder.Property(item => item.NumberLength).IsRequired();
        builder.HasOne<Branch>().WithMany().HasForeignKey(item => item.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FinancialYear>().WithMany().HasForeignKey(item => item.FinancialYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.TenantId, item.BranchId, item.FinancialYearId, item.VoucherType, item.SeriesName })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("IX_voucher_series_scope_name");
        builder.HasIndex(item => new { item.TenantId, item.BranchId, item.FinancialYearId, item.VoucherType })
            .IsUnique()
            .HasFilter("\"IsDefault\" = true AND \"IsActive\" = true AND \"IsDeleted\" = false")
            .HasDatabaseName("IX_voucher_series_single_default");
    }
}
