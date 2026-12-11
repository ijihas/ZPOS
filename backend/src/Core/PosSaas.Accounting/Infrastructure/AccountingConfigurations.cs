using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Accounting.Domain;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Accounting.Infrastructure;

internal sealed class AccountGroupConfiguration : IEntityTypeConfiguration<AccountGroup>
{
    public void Configure(EntityTypeBuilder<AccountGroup> builder)
    {
        builder.ToTable("account_groups", "accounting", table =>
            table.HasCheckConstraint("CK_account_groups_numbering", "\"LedgerNumberStep\" > 0 AND \"LedgerNumberWidth\" BETWEEN 1 AND 12 AND \"NextLedgerNumber\" >= 0"));
        builder.ConfigureBase();
        builder.Property(item => item.Code).HasMaxLength(32).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(128).IsRequired();
        builder.Property(item => item.NormalizedName).HasMaxLength(128).IsRequired();
        builder.Property(item => item.Classification).HasConversion<string>().HasMaxLength(16);
        builder.Property(item => item.CodePrefix).HasMaxLength(16).IsRequired();
        builder.HasOne(item => item.ParentGroup).WithMany(item => item.ChildGroups)
            .HasForeignKey(item => item.ParentGroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.Code }).IsUnique()
            .HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_account_groups_company_code");
        builder.HasIndex(item => new { item.TenantId, item.ParentGroupId, item.NormalizedName }).IsUnique()
            .HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_account_groups_company_parent_name");
        builder.HasIndex(item => new { item.TenantId, item.ParentGroupId, item.Name })
            .HasDatabaseName("IX_account_groups_company_parent");
    }
}

internal sealed class AccountGroupAuditConfiguration : IEntityTypeConfiguration<AccountGroupAudit>
{
    public void Configure(EntityTypeBuilder<AccountGroupAudit> builder)
    {
        builder.ToTable("account_group_audits", "accounting");
        builder.ConfigureBase();
        builder.Property(item => item.Action).HasMaxLength(32).IsRequired();
        builder.Property(item => item.BeforeJson).HasColumnType("jsonb");
        builder.Property(item => item.AfterJson).HasColumnType("jsonb");
        builder.HasOne(item => item.AccountGroup).WithMany().HasForeignKey(item => item.AccountGroupId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.AccountGroupId, item.CreatedAt })
            .HasDatabaseName("IX_account_group_audits_history");
    }
}

internal sealed class LedgerAccountConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable("ledger_accounts", "accounting");
        builder.ConfigureBase();
        builder.Property(item => item.Code).HasMaxLength(32).IsRequired();
        builder.Property(item => item.Name).HasMaxLength(200).IsRequired();
        builder.Property(item => item.NormalizedName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(512);
        builder.HasOne(item => item.AccountGroup).WithMany(item => item.LedgerAccounts)
            .HasForeignKey(item => item.AccountGroupId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.Code }).IsUnique()
            .HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_ledger_accounts_company_code");
        builder.HasIndex(item => new { item.TenantId, item.NormalizedName }).IsUnique()
            .HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_ledger_accounts_company_name");
        builder.HasIndex(item => new { item.TenantId, item.AccountGroupId, item.IsActive })
            .HasDatabaseName("IX_ledger_accounts_group_status");
    }
}

internal sealed class LedgerAccountAuditConfiguration : IEntityTypeConfiguration<LedgerAccountAudit>
{
    public void Configure(EntityTypeBuilder<LedgerAccountAudit> builder)
    {
        builder.ToTable("ledger_account_audits", "accounting");
        builder.ConfigureBase();
        builder.Property(item => item.Action).HasMaxLength(32).IsRequired();
        builder.Property(item => item.BeforeJson).HasColumnType("jsonb");
        builder.Property(item => item.AfterJson).HasColumnType("jsonb");
        builder.HasOne(item => item.LedgerAccount).WithMany().HasForeignKey(item => item.LedgerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.LedgerAccountId, item.CreatedAt })
            .HasDatabaseName("IX_ledger_account_audits_history");
    }
}

internal sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("journal_entries", "accounting");
        builder.ConfigureBase();
        builder.Property(item => item.Number).HasMaxLength(64).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(512).IsRequired();
        builder.Property(item => item.SourceModule).HasMaxLength(64);
        builder.Property(item => item.SourceReference).HasMaxLength(128);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Branch>().WithMany().HasForeignKey(item => item.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FinancialYear>().WithMany().HasForeignKey(item => item.FinancialYearId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.ReversalOfEntry).WithMany().HasForeignKey(item => item.ReversalOfEntryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new { item.TenantId, item.BranchId, item.FinancialYearId, item.Number })
            .IsUnique().HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_journal_entries_voucher_number");
        builder.HasIndex(item => new { item.TenantId, item.ReversalOfEntryId })
            .IsUnique().HasFilter("\"ReversalOfEntryId\" IS NOT NULL AND \"IsDeleted\" = false")
            .HasDatabaseName("IX_journal_entries_one_reversal");
        builder.HasIndex(item => new { item.TenantId, item.EntryDate, item.Status })
            .HasDatabaseName("IX_journal_entries_date_status");
    }
}

internal sealed class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.ToTable("journal_lines", "accounting", table =>
            table.HasCheckConstraint("CK_journal_lines_one_sided_amount",
                "\"Debit\" >= 0 AND \"Credit\" >= 0 AND ((\"Debit\" = 0 AND \"Credit\" > 0) OR (\"Credit\" = 0 AND \"Debit\" > 0))"));
        builder.ConfigureBase();
        builder.Property(item => item.Description).HasMaxLength(256);
        builder.Property(item => item.Debit).HasPrecision(18, 4);
        builder.Property(item => item.Credit).HasPrecision(18, 4);
        builder.HasOne(item => item.JournalEntry).WithMany(item => item.Lines)
            .HasForeignKey(item => item.JournalEntryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(item => item.LedgerAccount).WithMany(item => item.JournalLines)
            .HasForeignKey(item => item.LedgerAccountId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(item => new { item.TenantId, item.JournalEntryId, item.LineNumber }).IsUnique()
            .HasFilter("\"IsDeleted\" = false").HasDatabaseName("IX_journal_lines_entry_order");
        builder.HasIndex(item => new { item.TenantId, item.LedgerAccountId })
            .HasDatabaseName("IX_journal_lines_ledger");
    }
}
