using Microsoft.EntityFrameworkCore;
using PosSaas.Accounting.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Accounting.Application;

public sealed class JournalService(
    AppDbContext db,
    ITenantContext tenantContext,
    IVoucherNumberAllocator voucherNumbers) : IJournalService
{
    public async Task<JournalEntryPageResponse> GetJournalsAsync(
        DateOnly? fromDate, DateOnly? toDate, JournalEntryStatus? status,
        int page, int pageSize, CancellationToken ct)
    {
        ValidatePage(page, pageSize);
        ValidateDateRange(fromDate, toDate);
        var query = db.Set<JournalEntry>().AsNoTracking();
        if (fromDate is { } start) query = query.Where(item => item.EntryDate >= start);
        if (toDate is { } end) query = query.Where(item => item.EntryDate <= end);
        if (status.HasValue) query = query.Where(item => item.Status == status.Value);
        var count = await query.CountAsync(ct);
        var entries = await query.Include(item => item.Lines).ThenInclude(item => item.LedgerAccount)
            .ThenInclude(item => item.AccountGroup)
            .OrderByDescending(item => item.EntryDate)
            .ThenByDescending(item => item.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return new JournalEntryPageResponse(entries.Select(ToResponse).ToArray(), page, pageSize, count,
            (int)Math.Ceiling(count / (double)pageSize));
    }

    public async Task<JournalEntryResponse?> GetJournalAsync(Guid id, CancellationToken ct)
    {
        var entry = await GetJournalQuery().FirstOrDefaultAsync(item => item.Id == id, ct);
        return entry is null ? null : ToResponse(entry);
    }

    public async Task<JournalEntryResponse> CreateDraftAsync(CreateJournalEntryRequest request, CancellationToken ct)
    {
        var errors = AccountingRules.ValidateJournal(request.EntryDate, request.BranchId, request.FinancialYearId,
            request.Description, request.Lines);
        AddSourceErrors(errors, request.SourceModule, request.SourceReference);
        ThrowValidation(errors);
        ValidateAccountsRequest(request.Lines);
        await ValidateBranchAndYearAsync(request.BranchId, request.FinancialYearId, request.EntryDate, ct);
        await EnsureActiveAccountsAsync(request.Lines.Select(item => item.LedgerAccountId).Distinct().ToArray(), ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var allocation = await AllocateJournalNumberAsync(request.BranchId, request.FinancialYearId, ct);
        var entry = new JournalEntry
        {
            Number = allocation.DocumentNumber,
            EntryDate = request.EntryDate,
            BranchId = request.BranchId,
            FinancialYearId = request.FinancialYearId,
            Description = request.Description.Trim(),
            SourceModule = request.SourceModule?.Trim(),
            SourceReference = request.SourceReference?.Trim(),
        };
        AddLines(entry, request.Lines);
        db.Add(entry);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetJournalResponseAsync(entry.Id, ct);
    }

    public async Task<JournalEntryResponse?> UpdateDraftAsync(
        Guid id, UpdateJournalEntryRequest request, CancellationToken ct)
    {
        var errors = AccountingRules.ValidateJournal(request.EntryDate, request.BranchId, request.FinancialYearId,
            request.Description, request.Lines);
        AddSourceErrors(errors, request.SourceModule, request.SourceReference);
        ThrowValidation(errors);
        ValidateAccountsRequest(request.Lines);
        await ValidateBranchAndYearAsync(request.BranchId, request.FinancialYearId, request.EntryDate, ct);
        await EnsureActiveAccountsAsync(request.Lines.Select(item => item.LedgerAccountId).Distinct().ToArray(), ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var locked = await LockEntryAsync(id, ct);
        if (locked == Guid.Empty) return null;
        var entry = await db.Set<JournalEntry>().Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == locked, ct);
        if (entry is null) return null;
        if (entry.Status != JournalEntryStatus.Draft)
            throw new AccountingConflictException("Posted journal entries are immutable. Create a reversal instead.");

        entry.EntryDate = request.EntryDate;
        entry.BranchId = request.BranchId;
        entry.FinancialYearId = request.FinancialYearId;
        entry.Description = request.Description.Trim();
        entry.SourceModule = request.SourceModule?.Trim();
        entry.SourceReference = request.SourceReference?.Trim();
        var existingLines = entry.Lines.OrderBy(item => item.LineNumber).ToArray();
        var submittedLines = request.Lines.ToArray();
        for (var index = 0; index < Math.Min(existingLines.Length, submittedLines.Length); index++)
        {
            existingLines[index].LineNumber = index + 1;
            existingLines[index].LedgerAccountId = submittedLines[index].LedgerAccountId;
            existingLines[index].Description = submittedLines[index].Description?.Trim();
            existingLines[index].Debit = submittedLines[index].Debit;
            existingLines[index].Credit = submittedLines[index].Credit;
        }
        foreach (var obsolete in existingLines.Skip(submittedLines.Length))
            db.Remove(obsolete);
        if (existingLines.Length > submittedLines.Length)
            await db.SaveChangesAsync(ct);
        for (var index = existingLines.Length; index < submittedLines.Length; index++)
            AddLine(entry, index + 1, submittedLines[index]);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetJournalResponseAsync(entry.Id, ct);
    }

    public async Task<JournalEntryResponse?> PostAsync(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var locked = await LockEntryAsync(id, ct);
        if (locked == Guid.Empty) return null;
        var entry = await db.Set<JournalEntry>().Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == locked, ct);
        if (entry is null) return null;
        if (entry.Status != JournalEntryStatus.Draft)
            throw new AccountingConflictException("Only a draft journal can be posted.");
        EnsureBalanced(entry.Lines);
        await ValidateBranchAndYearAsync(entry.BranchId, entry.FinancialYearId, entry.EntryDate, ct);
        await EnsureActiveAccountsAsync(entry.Lines.Select(item => item.LedgerAccountId).Distinct().ToArray(), ct);
        entry.Status = JournalEntryStatus.Posted;
        entry.PostedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetJournalResponseAsync(entry.Id, ct);
    }

    public async Task<JournalEntryResponse?> ReverseAsync(
        Guid id, ReverseJournalEntryRequest request, CancellationToken ct)
    {
        if (request.ReversalDate == default)
            throw new AccountingValidationException("A reversal date is required.");
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 512)
            throw new AccountingValidationException("Reversal description is required and must be 512 characters or fewer.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var locked = await LockEntryAsync(id, ct);
        if (locked == Guid.Empty) return null;
        var original = await db.Set<JournalEntry>().Include(item => item.Lines)
            .FirstOrDefaultAsync(item => item.Id == locked, ct);
        if (original is null) return null;
        if (original.Status != JournalEntryStatus.Posted)
            throw new AccountingConflictException("Only a posted journal can be reversed.");
        if (await db.Set<JournalEntry>().AnyAsync(item => item.ReversalOfEntryId == original.Id, ct))
            throw new AccountingConflictException("This journal already has a reversal.");
        await ValidateBranchAndYearAsync(original.BranchId, request.FinancialYearId, request.ReversalDate, ct);
        await EnsureActiveAccountsAsync(original.Lines.Select(item => item.LedgerAccountId).Distinct().ToArray(), ct);
        var allocation = await AllocateJournalNumberAsync(original.BranchId, request.FinancialYearId, ct);
        var reversal = new JournalEntry
        {
            Number = allocation.DocumentNumber,
            EntryDate = request.ReversalDate,
            BranchId = original.BranchId,
            FinancialYearId = request.FinancialYearId,
            Description = request.Description.Trim(),
            SourceModule = "Accounting.Reversal",
            SourceReference = original.Number,
            Status = JournalEntryStatus.Posted,
            PostedAt = DateTime.UtcNow,
            ReversalOfEntryId = original.Id,
        };
        foreach (var line in original.Lines.OrderBy(item => item.LineNumber))
        {
            reversal.Lines.Add(new JournalLine
            {
                LineNumber = line.LineNumber,
                LedgerAccountId = line.LedgerAccountId,
                Description = line.Description,
                Debit = line.Credit,
                Credit = line.Debit,
            });
        }
        db.Add(reversal);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await GetJournalResponseAsync(reversal.Id, ct);
    }

    public async Task<GeneralLedgerPageResponse?> GetGeneralLedgerAsync(
        Guid accountId, DateOnly fromDate, DateOnly toDate, int page, int pageSize, CancellationToken ct)
    {
        ValidatePage(page, pageSize);
        ValidateDateRange(fromDate, toDate);
        var account = await db.Set<LedgerAccount>().AsNoTracking().Include(item => item.AccountGroup)
            .FirstOrDefaultAsync(item => item.Id == accountId, ct);
        if (account is null) return null;

        var accountLines = PostedLines().Where(item => item.LedgerAccountId == accountId);
        var openingBalance = await accountLines.Where(item => item.JournalEntry.EntryDate < fromDate)
            .SumAsync(item => item.Debit - item.Credit, ct);
        var periodLines = accountLines.Where(item =>
            item.JournalEntry.EntryDate >= fromDate && item.JournalEntry.EntryDate <= toDate);
        var totalCount = await periodLines.CountAsync(ct);
        var periodDebit = await periodLines.SumAsync(item => item.Debit, ct);
        var periodCredit = await periodLines.SumAsync(item => item.Credit, ct);
        var skippedBalance = page == 1
            ? 0m
            : await periodLines.OrderBy(item => item.JournalEntry.EntryDate)
                .ThenBy(item => item.JournalEntry.Number)
                .ThenBy(item => item.LineNumber)
                .Take((page - 1) * pageSize)
                .SumAsync(item => item.Debit - item.Credit, ct);
        var runningBalance = openingBalance + skippedBalance;
        var lines = await periodLines
            .OrderBy(item => item.JournalEntry.EntryDate)
            .ThenBy(item => item.JournalEntry.Number)
            .ThenBy(item => item.LineNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(item => new
            {
                item.JournalEntry.EntryDate,
                item.JournalEntry.Number,
                EntryDescription = item.JournalEntry.Description,
                LineDescription = item.Description,
                item.Debit,
                item.Credit,
            })
            .ToListAsync(ct);
        var responseLines = lines.Select(line =>
        {
            runningBalance += line.Debit - line.Credit;
            return new GeneralLedgerLineResponse(line.EntryDate, line.Number, line.EntryDescription,
                line.LineDescription, line.Debit, line.Credit, runningBalance);
        }).ToArray();
        return new GeneralLedgerPageResponse(ToResponse(account), responseLines, page, pageSize, totalCount,
            openingBalance, periodDebit, periodCredit, openingBalance + periodDebit - periodCredit);
    }

    public async Task<TrialBalanceResponse> GetTrialBalanceAsync(
        DateOnly fromDate, DateOnly toDate, CancellationToken ct)
    {
        ValidateDateRange(fromDate, toDate);
        var grouped = await PostedLines()
            .Where(item => item.JournalEntry.EntryDate <= toDate)
            .GroupBy(item => item.LedgerAccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Debit = group.Sum(item => item.Debit),
                Credit = group.Sum(item => item.Credit),
            })
            .ToDictionaryAsync(item => item.AccountId, ct);
        var accounts = await db.Set<LedgerAccount>().AsNoTracking().Include(item => item.AccountGroup)
            .OrderBy(item => item.Code).ToListAsync(ct);
        var rows = accounts.Select(account =>
        {
            grouped.TryGetValue(account.Id, out var amounts);
            var net = (amounts?.Debit ?? 0m) - (amounts?.Credit ?? 0m);
            var normalDebit = account.AccountGroup.Classification is AccountClassification.Asset or AccountClassification.Expense;
            return new TrialBalanceRowResponse(account.Id, account.Code, account.Name,
                account.AccountGroup.Classification,
                normalDebit ? Math.Max(0m, net) : Math.Max(0m, -net),
                normalDebit ? Math.Max(0m, -net) : Math.Max(0m, net));
        }).ToArray();
        return new TrialBalanceResponse(fromDate, toDate, rows, rows.Sum(item => item.Debit), rows.Sum(item => item.Credit));
    }

    public async Task<ProfitLossResponse> GetProfitLossAsync(
        DateOnly fromDate, DateOnly toDate, CancellationToken ct)
    {
        ValidateDateRange(fromDate, toDate);
        var balances = await GetAccountBalancesAsync(fromDate, toDate, ct);
        var income = balances.Where(item => item.Type == AccountClassification.Income)
            .Select(item => new ProfitLossRowResponse(item.AccountId, item.AccountCode, item.AccountName, item.Credit - item.Debit))
            .Where(item => item.Amount != 0m).OrderBy(item => item.Code).ToArray();
        var expenses = balances.Where(item => item.Type == AccountClassification.Expense)
            .Select(item => new ProfitLossRowResponse(item.AccountId, item.AccountCode, item.AccountName, item.Debit - item.Credit))
            .Where(item => item.Amount != 0m).OrderBy(item => item.Code).ToArray();
        var totalIncome = income.Sum(item => item.Amount);
        var totalExpenses = expenses.Sum(item => item.Amount);
        return new ProfitLossResponse(fromDate, toDate, income, expenses, totalIncome, totalExpenses, totalIncome - totalExpenses);
    }

    public async Task<BalanceSheetResponse> GetBalanceSheetAsync(DateOnly asOfDate, CancellationToken ct)
    {
        if (asOfDate == default) throw new AccountingValidationException("As Of date is required.");
        var balances = await GetAccountBalancesAsync(null, asOfDate, ct);
        var assets = balances.Where(item => item.Type == AccountClassification.Asset)
            .Select(item => new ProfitLossRowResponse(item.AccountId, item.AccountCode, item.AccountName, item.Debit - item.Credit))
            .Where(item => item.Amount != 0m).OrderBy(item => item.Code).ToArray();
        var liabilities = balances.Where(item => item.Type == AccountClassification.Liability)
            .Select(item => new ProfitLossRowResponse(item.AccountId, item.AccountCode, item.AccountName, item.Credit - item.Debit))
            .Where(item => item.Amount != 0m).OrderBy(item => item.Code).ToArray();
        var equity = balances.Where(item => item.Type == AccountClassification.Equity)
            .Select(item => new ProfitLossRowResponse(item.AccountId, item.AccountCode, item.AccountName, item.Credit - item.Debit))
            .Where(item => item.Amount != 0m).OrderBy(item => item.Code).ToArray();
        var earnings = balances.Where(item => item.Type == AccountClassification.Income)
                .Sum(item => item.Credit - item.Debit)
            - balances.Where(item => item.Type == AccountClassification.Expense)
                .Sum(item => item.Debit - item.Credit);
        var totalAssets = assets.Sum(item => item.Amount);
        var totalLiabilities = liabilities.Sum(item => item.Amount);
        var totalEquity = equity.Sum(item => item.Amount) + earnings;
        return new BalanceSheetResponse(asOfDate, assets, liabilities, equity, totalAssets, totalLiabilities,
            totalEquity, earnings);
    }

    private async Task<IReadOnlyList<GeneralLedgerBalanceResponse>> GetAccountBalancesAsync(
        DateOnly? fromDate, DateOnly toDate, CancellationToken ct)
    {
        var query = PostedLines().Where(item => item.JournalEntry.EntryDate <= toDate);
        if (fromDate is { } start) query = query.Where(item => item.JournalEntry.EntryDate >= start);
        var balances = await query.GroupBy(item => item.LedgerAccountId)
            .Select(group => new
            {
                AccountId = group.Key,
                Debit = group.Sum(item => item.Debit),
                Credit = group.Sum(item => item.Credit),
            })
            .ToDictionaryAsync(item => item.AccountId, ct);
        var accounts = await db.Set<LedgerAccount>().AsNoTracking().Include(item => item.AccountGroup).ToListAsync(ct);
        return accounts.Select(account =>
        {
            balances.TryGetValue(account.Id, out var amounts);
            var debit = amounts?.Debit ?? 0m;
            var credit = amounts?.Credit ?? 0m;
            return new GeneralLedgerBalanceResponse(account.Id, account.Code, account.Name,
                account.AccountGroup.Classification, debit, credit, debit - credit);
        }).ToArray();
    }

    private IQueryable<JournalLine> PostedLines() =>
        db.Set<JournalLine>().AsNoTracking()
            .Where(item => item.JournalEntry.Status == JournalEntryStatus.Posted);

    private async Task ValidateBranchAndYearAsync(
        Guid branchId, Guid financialYearId, DateOnly entryDate, CancellationToken ct)
    {
        if (tenantContext.BranchId is { } selectedBranch && selectedBranch != branchId)
            throw new UnauthorizedAccessException("The selected branch is outside the current user's scope.");
        var branchExists = await db.Set<Branch>().AnyAsync(item => item.Id == branchId, ct);
        if (!branchExists) throw new AccountingValidationException("The selected branch is not part of this company.");
        var year = await db.Set<FinancialYear>().FirstOrDefaultAsync(item => item.Id == financialYearId, ct);
        if (year is null) throw new AccountingValidationException("The selected financial year is not part of this company.");
        if (!year.IsActive || year.IsClosed)
            throw new AccountingConflictException("Journal entries cannot be created or posted in a closed or inactive financial year.");
        if (entryDate < year.StartDate || entryDate > year.EndDate)
            throw new AccountingValidationException("Journal date must be within the selected financial year.");
    }

    private async Task EnsureActiveAccountsAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken ct)
    {
        var activeCount = await db.Set<LedgerAccount>().CountAsync(item => accountIds.Contains(item.Id)
            && item.IsActive && item.AccountGroup.IsActive && item.AccountGroup.AllowsPosting, ct);
        if (activeCount != accountIds.Distinct().Count())
            throw new AccountingValidationException("Every journal line must use an active posting ledger from this company.");
    }

    private async Task<VoucherNumberAllocation> AllocateJournalNumberAsync(
        Guid branchId, Guid financialYearId, CancellationToken ct)
    {
        try
        {
            return await voucherNumbers.AllocateAsync(branchId, financialYearId, VoucherType.JournalVoucher,
                cancellationToken: ct);
        }
        catch (InvalidOperationException exception)
        {
            throw new AccountingConflictException(exception.Message);
        }
    }

    private async Task<Guid> LockEntryAsync(Guid id, CancellationToken ct) =>
        await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value"
            FROM "accounting"."journal_entries"
            WHERE "Id" = {id} AND "TenantId" = {tenantContext.TenantId} AND "IsDeleted" = false
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);

    private async Task<JournalEntryResponse> GetJournalResponseAsync(Guid id, CancellationToken ct)
    {
        var entry = await GetJournalQuery().FirstAsync(item => item.Id == id, ct);
        return ToResponse(entry);
    }

    private IQueryable<JournalEntry> GetJournalQuery() =>
        db.Set<JournalEntry>().AsNoTracking()
            .Include(item => item.Lines).ThenInclude(item => item.LedgerAccount)
            .ThenInclude(item => item.AccountGroup);

    private static void AddLines(JournalEntry entry, IReadOnlyList<JournalLineRequest> lines)
    {
        for (var index = 0; index < lines.Count; index++)
            AddLine(entry, index + 1, lines[index]);
    }

    private static void AddLine(JournalEntry entry, int lineNumber, JournalLineRequest request) =>
        entry.Lines.Add(new JournalLine
        {
            LineNumber = lineNumber,
            LedgerAccountId = request.LedgerAccountId,
            Description = request.Description?.Trim(),
            Debit = request.Debit,
            Credit = request.Credit,
        });

    private static void EnsureBalanced(IEnumerable<JournalLine> lines)
    {
        var materialized = lines.ToArray();
        if (materialized.Length < 2)
            throw new AccountingValidationException("A journal needs at least two lines.");
        if (materialized.Any(item => item.Debit < 0 || item.Credit < 0
                || (item.Debit == 0) == (item.Credit == 0)
                || (item.Debit > 0 && item.Credit > 0)))
            throw new AccountingValidationException("Each journal line must have one positive debit or one positive credit.");
        if (decimal.Round(materialized.Sum(item => item.Debit), 4) != decimal.Round(materialized.Sum(item => item.Credit), 4))
            throw new AccountingValidationException("Journal debits and credits must balance before posting.");
    }

    private static JournalEntryResponse ToResponse(JournalEntry entry)
    {
        var lines = entry.Lines.OrderBy(item => item.LineNumber).Select(item => new JournalLineResponse(
            item.LineNumber, item.LedgerAccountId, item.LedgerAccount.Code, item.LedgerAccount.Name,
            item.Description, item.Debit, item.Credit)).ToArray();
        return new JournalEntryResponse(entry.Id, entry.Number, entry.EntryDate, entry.BranchId,
            entry.FinancialYearId, entry.Description, entry.SourceModule, entry.SourceReference,
            entry.Status, entry.PostedAt, entry.ReversalOfEntryId,
            lines.Sum(item => item.Debit), lines.Sum(item => item.Credit), lines);
    }

    private static LedgerAccountResponse ToResponse(LedgerAccount account) =>
        new(account.Id, account.Code, account.Name, account.AccountGroupId,
            account.AccountGroup.Code, account.AccountGroup.Name, account.AccountGroup.Classification,
            account.IsActive, account.IsSystemRequired, account.Description);

    private static void AddSourceErrors(Dictionary<string, string[]> errors, string? sourceModule, string? sourceReference)
    {
        if (sourceModule?.Length > 64) errors["sourceModule"] = ["Source module must be 64 characters or fewer."];
        if (sourceReference?.Length > 128) errors["sourceReference"] = ["Source reference must be 128 characters or fewer."];
    }

    private static void ValidateAccountsRequest(IReadOnlyCollection<JournalLineRequest> lines)
    {
        if (lines.Count > 500) throw new AccountingValidationException("A journal can contain no more than 500 lines.");
    }

    private static void ThrowValidation(Dictionary<string, string[]> errors)
    {
        if (errors.Count != 0)
            throw new AccountingValidationException(string.Join(" ", errors.Values.SelectMany(item => item)));
    }

    private static void ValidatePage(int page, int pageSize)
    {
        if (page < 1 || pageSize is not (10 or 25 or 50 or 100))
            throw new AccountingValidationException("Page must be positive and page size must be 10, 25, 50 or 100.");
    }

    private static void ValidateDateRange(DateOnly? fromDate, DateOnly? toDate)
    {
        if (fromDate is { } start && start == default || toDate is { } end && end == default)
            throw new AccountingValidationException("Date range is invalid.");
        if (fromDate is { } from && toDate is { } to && from > to)
            throw new AccountingValidationException("Date range must be valid and From must be on or before To.");
    }
}
