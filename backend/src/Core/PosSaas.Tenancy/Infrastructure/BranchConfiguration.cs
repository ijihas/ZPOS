// EF Core mapping for Branch; a partial unique index allows one head office per company.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Infrastructure;

internal sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> builder)
    {
        builder.ToTable("branches", "tenancy");
        builder.ConfigureBase();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Code).HasMaxLength(32);
        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => e.TenantId).IsUnique().HasFilter("\"IsHeadOffice\" AND NOT \"IsDeleted\"").HasDatabaseName("IX_branches_single_head_office");
        builder.HasIndex(e => new { e.TenantId, e.Code }).IsUnique()
            .HasFilter("\"Code\" IS NOT NULL AND \"IsDeleted\" = false")
            .HasDatabaseName("IX_branches_tenant_code");
    }
}
