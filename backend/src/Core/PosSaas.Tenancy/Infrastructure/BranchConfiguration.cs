// EF Core mapping for Branch: unique live code per company and a single live head office.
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
        builder.Property(e => e.Code).HasMaxLength(16).IsRequired();
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.Phone).HasMaxLength(32);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => e.TenantId).IsUnique().HasFilter("\"IsHeadOffice\" AND NOT \"IsDeleted\"").HasDatabaseName("IX_branches_single_head_office");
        builder.HasIndex(e => new { e.TenantId, e.Code }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}
