using PosSaas.SharedKernel;

namespace PosSaas.Accounting.Domain;

public enum AccountClassification
{
    Asset,
    Liability,
    Equity,
    Income,
    Expense,
}

public enum JournalEntryStatus
{
    Draft,
    Posted,
}

public sealed class AccountGroup : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public Guid? ParentGroupId { get; set; }
    public AccountGroup? ParentGroup { get; set; }
    public List<AccountGroup> ChildGroups { get; set; } = [];
    public AccountClassification Classification { get; set; }
    public bool AllowsPosting { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSystemRequired { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public string CodePrefix { get; set; } = string.Empty;
    public long NextLedgerNumber { get; set; }
    public long LedgerNumberStep { get; set; } = 1;
    public int LedgerNumberWidth { get; set; } = 2;
    public List<LedgerAccount> LedgerAccounts { get; set; } = [];
}

public sealed class AccountGroupAudit : BaseEntity
{
    public Guid AccountGroupId { get; set; }
    public AccountGroup AccountGroup { get; set; } = null!;
    public string Action { get; set; } = string.Empty;
    public Guid? ChangedByUserId { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
}

public sealed class LedgerAccount : BaseEntity
{
    public Guid AccountGroupId { get; set; }
    public AccountGroup AccountGroup { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSystemRequired { get; set; }
    public List<JournalLine> JournalLines { get; set; } = [];
}

public sealed class LedgerAccountAudit : BaseEntity
{
    public Guid LedgerAccountId { get; set; }
    public LedgerAccount LedgerAccount { get; set; } = null!;
    public string Action { get; set; } = string.Empty;
    public Guid? ChangedByUserId { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson { get; set; }
}

public sealed class JournalEntry : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public DateOnly EntryDate { get; set; }
    public Guid BranchId { get; set; }
    public Guid FinancialYearId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? SourceModule { get; set; }
    public string? SourceReference { get; set; }
    public JournalEntryStatus Status { get; set; } = JournalEntryStatus.Draft;
    public DateTime? PostedAt { get; set; }
    public Guid? ReversalOfEntryId { get; set; }
    public JournalEntry? ReversalOfEntry { get; set; }
    public List<JournalLine> Lines { get; set; } = [];
}

public sealed class JournalLine : BaseEntity
{
    public Guid JournalEntryId { get; set; }
    public JournalEntry JournalEntry { get; set; } = null!;
    public int LineNumber { get; set; }
    public Guid LedgerAccountId { get; set; }
    public LedgerAccount LedgerAccount { get; set; } = null!;
    public string? Description { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
}
