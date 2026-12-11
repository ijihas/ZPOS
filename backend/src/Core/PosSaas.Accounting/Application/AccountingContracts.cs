using PosSaas.Accounting.Domain;

namespace PosSaas.Accounting.Application;

/// <summary>Payload for creating a hierarchical account group.</summary>
public sealed record CreateAccountGroupRequest(
    string Code,
    string Name,
    Guid? ParentGroupId,
    AccountClassification Classification,
    bool AllowsPosting,
    string CodePrefix,
    int LedgerNumberWidth,
    long LedgerNumberStep,
    bool IsActive = true);

/// <summary>Payload for updating a group without changing its code-number sequence.</summary>
public sealed record UpdateAccountGroupRequest(
    string Name,
    Guid? ParentGroupId,
    AccountClassification Classification,
    bool AllowsPosting,
    bool IsActive,
    string CodePrefix,
    int LedgerNumberWidth,
    long LedgerNumberStep,
    string? Code = null);

/// <summary>Account group with its hierarchy and code-generation settings.</summary>
public sealed record AccountGroupResponse(
    Guid Id,
    string Code,
    string Name,
    Guid? ParentGroupId,
    string? ParentGroupName,
    AccountClassification Classification,
    bool AllowsPosting,
    bool IsActive,
    bool IsSystemRequired,
    string CodePrefix,
    int LedgerNumberWidth,
    long LedgerNumberStep,
    IReadOnlyList<AccountGroupResponse> Children,
    bool HasChildren = false)
{
    public string NormalBalance => Classification is AccountClassification.Asset or AccountClassification.Expense
        ? "Debit"
        : "Credit";
}

/// <summary>A page of matching account groups with ancestor paths preserved.</summary>
public sealed record AccountGroupPageResponse(
    IReadOnlyList<AccountGroupResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

/// <summary>Suggested unique group code based on its parent and name.</summary>
public sealed record NextAccountGroupCodeResponse(string Code);

/// <summary>Payload for creating a ledger account. An empty code requests automatic allocation.</summary>
public sealed record CreateLedgerAccountRequest(
    string? Code,
    string Name,
    Guid AccountGroupId,
    bool IsActive,
    string? Description);

/// <summary>Payload for editing a ledger account.</summary>
public sealed record UpdateLedgerAccountRequest(
    string Code,
    string Name,
    Guid AccountGroupId,
    bool IsActive,
    string? Description);

/// <summary>Ledger account returned to list and detail clients.</summary>
public sealed record LedgerAccountResponse(
    Guid Id,
    string Code,
    string Name,
    Guid AccountGroupId,
    string AccountGroupCode,
    string AccountGroupName,
    AccountClassification Type,
    bool IsActive,
    bool IsSystemRequired,
    string? Description);

/// <summary>A page of company ledger accounts and its filtered total.</summary>
public sealed record LedgerAccountPageResponse(
    IReadOnlyList<LedgerAccountResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

/// <summary>Suggested ledger code generated from a group's locked sequence.</summary>
public sealed record NextLedgerCodeResponse(string Code);

/// <summary>One mapped row submitted for preview or import.</summary>
public sealed record LedgerAccountImportRowRequest(
    int RowNumber,
    string? Code,
    string Name,
    string ParentGroup,
    string LedgerType,
    string ActiveStatus);

/// <summary>Validation outcome for one account-import row.</summary>
public sealed record LedgerAccountImportRowResult(
    int RowNumber,
    string? Code,
    string Name,
    string ParentGroup,
    AccountClassification? Type,
    bool? IsActive,
    IReadOnlyList<string> Errors);

/// <summary>Import preview summary with row-level validation details.</summary>
public sealed record LedgerAccountImportPreviewResponse(
    int TotalRows,
    int ValidRows,
    int InvalidRows,
    IReadOnlyList<LedgerAccountImportRowResult> Rows);

/// <summary>Ledger details used by the Tax Master mapping control.</summary>
public sealed record LedgerAccountLookupResponse(
    Guid Id,
    string Code,
    string Name,
    AccountClassification Type);

/// <summary>Historical before-and-after values for a ledger account mutation.</summary>
public sealed record LedgerAccountAuditResponse(
    Guid Id,
    string Action,
    Guid? ChangedByUserId,
    DateTime CreatedAt,
    string? BeforeJson,
    string? AfterJson);

/// <summary>Filtered account balance at a reporting date.</summary>
public sealed record GeneralLedgerBalanceResponse(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountClassification Type,
    decimal Debit,
    decimal Credit,
    decimal Balance);

/// <summary>General Ledger page for one account over an inclusive date range.</summary>
public sealed record GeneralLedgerPageResponse(
    LedgerAccountResponse Account,
    IReadOnlyList<GeneralLedgerLineResponse> Lines,
    int Page,
    int PageSize,
    int TotalCount,
    decimal OpeningBalance,
    decimal PeriodDebit,
    decimal PeriodCredit,
    decimal ClosingBalance);

/// <summary>One posted journal line in General Ledger order.</summary>
public sealed record GeneralLedgerLineResponse(
    DateOnly Date,
    string JournalNumber,
    string Description,
    string? LineDescription,
    decimal Debit,
    decimal Credit,
    decimal RunningBalance);

/// <summary>One account row in the Trial Balance report.</summary>
public sealed record TrialBalanceRowResponse(
    Guid AccountId,
    string Code,
    string Name,
    AccountClassification Type,
    decimal Debit,
    decimal Credit);

/// <summary>Trial Balance totals and account rows for a reporting period.</summary>
public sealed record TrialBalanceResponse(
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<TrialBalanceRowResponse> Accounts,
    decimal TotalDebit,
    decimal TotalCredit);

/// <summary>One revenue or expense line in the Profit and Loss report.</summary>
public sealed record ProfitLossRowResponse(Guid AccountId, string Code, string Name, decimal Amount);

/// <summary>Profit and Loss report for an inclusive date range.</summary>
public sealed record ProfitLossResponse(
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<ProfitLossRowResponse> Income,
    IReadOnlyList<ProfitLossRowResponse> Expenses,
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal NetProfit);

/// <summary>Balance Sheet totals and account balances as of a date.</summary>
public sealed record BalanceSheetResponse(
    DateOnly AsOfDate,
    IReadOnlyList<ProfitLossRowResponse> Assets,
    IReadOnlyList<ProfitLossRowResponse> Liabilities,
    IReadOnlyList<ProfitLossRowResponse> Equity,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal CurrentEarnings);

/// <summary>Payload for creating a balanced journal draft.</summary>
public sealed record CreateJournalEntryRequest(
    DateOnly EntryDate,
    Guid BranchId,
    Guid FinancialYearId,
    string Description,
    string? SourceModule,
    string? SourceReference,
    IReadOnlyList<JournalLineRequest> Lines);

/// <summary>Payload for editing a journal draft.</summary>
public sealed record UpdateJournalEntryRequest(
    DateOnly EntryDate,
    Guid BranchId,
    Guid FinancialYearId,
    string Description,
    string? SourceModule,
    string? SourceReference,
    IReadOnlyList<JournalLineRequest> Lines);

/// <summary>Debit or credit line submitted with a journal entry.</summary>
public sealed record JournalLineRequest(
    Guid LedgerAccountId,
    string? Description,
    decimal Debit,
    decimal Credit);

/// <summary>Journal entry summary including totals and posting status.</summary>
public sealed record JournalEntryResponse(
    Guid Id,
    string Number,
    DateOnly EntryDate,
    Guid BranchId,
    Guid FinancialYearId,
    string Description,
    string? SourceModule,
    string? SourceReference,
    JournalEntryStatus Status,
    DateTime? PostedAt,
    Guid? ReversalOfEntryId,
    decimal TotalDebit,
    decimal TotalCredit,
    IReadOnlyList<JournalLineResponse> Lines);

/// <summary>Page of journal entries in the selected company's accounting scope.</summary>
public sealed record JournalEntryPageResponse(
    IReadOnlyList<JournalEntryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

/// <summary>Payload for creating an immutable reversing journal.</summary>
public sealed record ReverseJournalEntryRequest(
    DateOnly ReversalDate,
    Guid FinancialYearId,
    string Description);

/// <summary>Journal line with its resolved ledger account.</summary>
public sealed record JournalLineResponse(
    int LineNumber,
    Guid LedgerAccountId,
    string AccountCode,
    string AccountName,
    string? Description,
    decimal Debit,
    decimal Credit);
