using PosSaas.Accounting.Domain;

namespace PosSaas.Accounting.Application;

public interface IJournalService
{
    Task<JournalEntryPageResponse> GetJournalsAsync(
        DateOnly? fromDate, DateOnly? toDate, JournalEntryStatus? status,
        int page, int pageSize, CancellationToken ct);
    Task<JournalEntryResponse?> GetJournalAsync(Guid id, CancellationToken ct);
    Task<JournalEntryResponse> CreateDraftAsync(CreateJournalEntryRequest request, CancellationToken ct);
    Task<JournalEntryResponse?> UpdateDraftAsync(Guid id, UpdateJournalEntryRequest request, CancellationToken ct);
    Task<JournalEntryResponse?> PostAsync(Guid id, CancellationToken ct);
    Task<JournalEntryResponse?> ReverseAsync(Guid id, ReverseJournalEntryRequest request, CancellationToken ct);
    Task<GeneralLedgerPageResponse?> GetGeneralLedgerAsync(
        Guid accountId, DateOnly fromDate, DateOnly toDate, int page, int pageSize, CancellationToken ct);
    Task<TrialBalanceResponse> GetTrialBalanceAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct);
    Task<ProfitLossResponse> GetProfitLossAsync(DateOnly fromDate, DateOnly toDate, CancellationToken ct);
    Task<BalanceSheetResponse> GetBalanceSheetAsync(DateOnly asOfDate, CancellationToken ct);
}

public sealed class JournalNotFoundException(string message) : Exception(message);
