using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Infrastructure;

internal sealed class VoucherNumberReservationConfiguration : IEntityTypeConfiguration<VoucherNumberReservation>
{
    public void Configure(EntityTypeBuilder<VoucherNumberReservation> builder)
    {
        builder.ToTable("voucher_number_reservations", "tenancy");
        builder.ConfigureBase();
        builder.Property(item => item.VoucherType).HasConversion<string>().HasMaxLength(48).IsRequired();
        builder.Property(item => item.DocumentNumber).HasMaxLength(128).IsRequired();
        builder.Property(item => item.SequenceNumber).IsRequired();
        builder.HasOne<VoucherSeries>().WithMany().HasForeignKey(item => item.VoucherSeriesId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FinancialYear>().WithMany().HasForeignKey(item => item.FinancialYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.TenantId, item.FinancialYearId, item.DocumentNumber })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("IX_voucher_number_reservations_unique_document_number");
        builder.HasIndex(item => item.VoucherSeriesId);
    }
}
