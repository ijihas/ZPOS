using PosSaas.Accounting.Domain;

namespace PosSaas.Accounting.Application;

public interface ILedgerAccountService
{
    Task<IReadOnlyList<AccountGroupResponse>> GetGroupsAsync(bool includeInactive, CancellationToken ct);
    Task<AccountGroupPageResponse> GetGroupsPageAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<AccountGroupResponse?> GetGroupAsync(Guid id, CancellationToken ct);
    Task<NextAccountGroupCodeResponse> GetNextGroupCodeAsync(Guid parentGroupId, string name, CancellationToken ct);
    Task<AccountGroupResponse> CreateGroupAsync(CreateAccountGroupRequest request, CancellationToken ct);
    Task<AccountGroupResponse?> UpdateGroupAsync(Guid id, UpdateAccountGroupRequest request, CancellationToken ct);
    Task<AccountGroupResponse?> DeactivateGroupAsync(Guid id, CancellationToken ct);
    Task<LedgerAccountPageResponse> GetAccountsAsync(
        string? search, Guid? accountGroupId, AccountClassification? type, bool? isActive,
        int page, int pageSize, CancellationToken ct);
    Task<LedgerAccountResponse?> GetAccountAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<LedgerAccountAuditResponse>?> GetAuditHistoryAsync(Guid id, CancellationToken ct);
    Task<LedgerAccountResponse> CreateAccountAsync(CreateLedgerAccountRequest request, CancellationToken ct);
    Task<LedgerAccountResponse?> UpdateAccountAsync(Guid id, UpdateLedgerAccountRequest request, CancellationToken ct);
    Task<LedgerAccountResponse?> DeactivateAccountAsync(Guid id, CancellationToken ct);
    Task<NextLedgerCodeResponse> GetNextCodeAsync(Guid accountGroupId, CancellationToken ct);
    Task<LedgerAccountImportPreviewResponse> PreviewImportAsync(
        IReadOnlyCollection<LedgerAccountImportRowRequest> rows, CancellationToken ct);
    Task<LedgerAccountImportPreviewResponse> ImportAsync(
        IReadOnlyCollection<LedgerAccountImportRowRequest> rows, CancellationToken ct);
    Task<byte[]> ExportCsvAsync(string? search, Guid? accountGroupId, AccountClassification? type, bool? isActive, CancellationToken ct);
    Task<LedgerAccountLookupResponse?> GetActiveTaxAccountAsync(
        Guid id, TaxAccountRole role, CancellationToken ct);
}

public enum TaxAccountRole
{
    Input,
    Output,
    Other,
}

public interface ILedgerAccountLookup
{
    Task<LedgerAccountLookupResponse?> GetActiveTaxAccountAsync(
        Guid id, TaxAccountRole role, CancellationToken ct);
}

public sealed class AccountingConflictException(string message) : Exception(message);

public sealed class AccountingValidationException(string message) : Exception(message);

public sealed class LedgerAccountImportException(LedgerAccountImportPreviewResponse preview)
    : Exception("One or more import rows are invalid.")
{
    public LedgerAccountImportPreviewResponse Preview { get; } = preview;
}
