using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Infrastructure;

internal sealed class FinancialYearConfiguration : IEntityTypeConfiguration<FinancialYear>
{
    public void Configure(EntityTypeBuilder<FinancialYear> builder)
    {
        builder.ToTable("financial_years", "tenancy", table =>
        {
            table.HasCheckConstraint("CK_financial_years_date_range", "\"EndDate\" >= \"StartDate\"");
            table.HasCheckConstraint("CK_financial_years_default_active", "NOT \"IsDefault\" OR (\"IsActive\" AND NOT \"IsClosed\")");
        });
        builder.ConfigureBase();
        builder.Property(item => item.Name).HasMaxLength(64).IsRequired();
        builder.Property(item => item.StartDate).IsRequired();
        builder.Property(item => item.EndDate).IsRequired();
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.StartDate, item.EndDate })
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("IX_financial_years_tenant_dates");
        builder.HasIndex(item => item.TenantId)
            .IsUnique()
            .HasFilter("\"IsDefault\" = true AND \"IsDeleted\" = false")
            .HasDatabaseName("IX_financial_years_single_default");
    }
}
