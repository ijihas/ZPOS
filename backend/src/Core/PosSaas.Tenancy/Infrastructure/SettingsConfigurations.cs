// EF Core mappings for company settings, numbering rules, document sequences and payment methods.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Infrastructure;

internal sealed class CompanySettingsConfiguration : IEntityTypeConfiguration<CompanySettings>
{
    public void Configure(EntityTypeBuilder<CompanySettings> builder)
    {
        builder.ToTable("company_settings", "tenancy");
        builder.ConfigureBase();
        builder.Property(e => e.DefaultTaxRate).HasPrecision(5, 2);
        builder.Property(e => e.ReceiptHeader).HasMaxLength(500);
        builder.Property(e => e.ReceiptFooter).HasMaxLength(500);
        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(e => e.TenantId).IsUnique();
    }
}

internal sealed class NumberingRuleConfiguration : IEntityTypeConfiguration<NumberingRule>
{
    public void Configure(EntityTypeBuilder<NumberingRule> builder)
    {
        builder.ToTable("numbering_rules", "tenancy");
        builder.ConfigureBase();
        builder.Property(e => e.DocumentType).HasMaxLength(64).IsRequired();
        builder.Property(e => e.Prefix).HasMaxLength(NumberFormat.MaxPrefixLength).IsRequired();
        builder.HasIndex(e => new { e.TenantId, e.DocumentType }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}

internal sealed class DocumentSequenceConfiguration : IEntityTypeConfiguration<DocumentSequence>
{
    public void Configure(EntityTypeBuilder<DocumentSequence> builder)
    {
        builder.ToTable("document_sequences", "tenancy");
        builder.ConfigureBase();
        builder.Property(e => e.DocumentType).HasMaxLength(64).IsRequired();
        builder.Property(e => e.FinancialYear).HasMaxLength(8).IsRequired();
        // Not filtered: the ON CONFLICT target of the atomic increment must be a plain unique index.
        builder.HasIndex(e => new { e.TenantId, e.BranchId, e.DocumentType, e.FinancialYear }).IsUnique()
            .HasDatabaseName("IX_document_sequences_key");
    }
}

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("payment_methods", "tenancy");
        builder.ConfigureBase();
        builder.Property(e => e.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(e => e.Name).HasMaxLength(64).IsRequired();
        builder.HasIndex(e => new { e.TenantId, e.Name }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}
