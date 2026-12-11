using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using PosSaas.Accounting.Application;
using PosSaas.Accounting.Domain;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Accounting.Endpoints;

internal static class AccountingEndpoints
{
    public static IEndpointRouteBuilder MapAccountingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var groups = endpoints.MapGroup("/api/account-groups")
            .WithTags("Account Groups")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        groups.MapGet("/", GetGroups)
            .WithName("GetAccountGroups")
            .WithSummary("Get company account groups and hierarchy")
            .Produces<IReadOnlyList<AccountGroupResponse>>();
        groups.MapGet("/page", GetGroupsPage)
            .WithName("GetAccountGroupsPage")
            .WithSummary("Search and page company account groups while preserving ancestor paths")
            .Produces<AccountGroupPageResponse>()
            .ProducesValidationProblem();
        groups.MapGet("/next-code", GetNextGroupCode)
            .WithName("GetNextAccountGroupCode")
            .WithSummary("Suggest a unique group code based on its parent and name")
            .Produces<NextAccountGroupCodeResponse>()
            .ProducesValidationProblem();
        groups.MapGet("/{id:guid}", GetGroup)
            .WithName("GetAccountGroup")
            .WithSummary("Get one company account group with its hierarchy")
            .Produces<AccountGroupResponse>()
            .Produces(StatusCodes.Status404NotFound);
        groups.MapPost("/", CreateGroup)
            .WithName("CreateAccountGroup")
            .WithSummary("Create an account group")
            .Produces<AccountGroupResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        groups.MapPut("/{id:guid}", UpdateGroup)
            .WithName("UpdateAccountGroup")
            .WithSummary("Update an account group hierarchy and numbering settings")
            .Produces<AccountGroupResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        groups.MapPost("/{id:guid}/deactivate", DeactivateGroup)
            .WithName("DeactivateAccountGroup")
            .WithSummary("Deactivate an unused account group without deleting its history")
            .Produces<AccountGroupResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var accounts = endpoints.MapGroup("/api/accounts")
            .WithTags("Chart of Accounts")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        accounts.MapGet("/", GetAccounts)
            .WithName("GetLedgerAccounts")
            .WithSummary("Search, filter and page company ledger accounts")
            .Produces<LedgerAccountPageResponse>()
            .ProducesValidationProblem();
        accounts.MapGet("/next-code", GetNextCode)
            .WithName("GetNextLedgerCode")
            .WithSummary("Suggest the next available code for a posting group")
            .Produces<NextLedgerCodeResponse>()
            .ProducesValidationProblem();
        accounts.MapGet("/export", ExportAccounts)
            .WithName("ExportLedgerAccounts")
            .WithSummary("Export filtered ledger accounts as CSV")
            .Produces(StatusCodes.Status200OK, contentType: "text/csv");
        accounts.MapPost("/import/preview", PreviewImport)
            .WithName("PreviewLedgerAccountImport")
            .WithSummary("Validate account rows before import")
            .Produces<LedgerAccountImportPreviewResponse>()
            .ProducesValidationProblem();
        accounts.MapPost("/import", ImportAccounts)
            .WithName("ImportLedgerAccounts")
            .WithSummary("Atomically import validated ledger accounts")
            .Produces<LedgerAccountImportPreviewResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        accounts.MapGet("/{id:guid}/audit", GetAuditHistory)
            .WithName("GetLedgerAccountAuditHistory")
            .WithSummary("Get ledger account change history")
            .Produces<IReadOnlyList<LedgerAccountAuditResponse>>()
            .Produces(StatusCodes.Status404NotFound);
        accounts.MapGet("/{id:guid}", GetAccount)
            .WithName("GetLedgerAccount")
            .WithSummary("Get one company ledger account")
            .Produces<LedgerAccountResponse>()
            .Produces(StatusCodes.Status404NotFound);
        accounts.MapPost("/", CreateAccount)
            .WithName("CreateLedgerAccount")
            .WithSummary("Create a ledger account with a unique manual or generated code")
            .Produces<LedgerAccountResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        accounts.MapPut("/{id:guid}", UpdateAccount)
            .WithName("UpdateLedgerAccount")
            .WithSummary("Edit a company ledger account")
            .Produces<LedgerAccountResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        accounts.MapPost("/{id:guid}/deactivate", DeactivateAccount)
            .WithName("DeactivateLedgerAccount")
            .WithSummary("Deactivate an unused or zero-balance ledger account")
            .Produces<LedgerAccountResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var journals = endpoints.MapGroup("/api/journals")
            .WithTags("Journal Entries")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        journals.MapGet("/", GetJournals)
            .WithName("GetJournalEntries")
            .WithSummary("List and page company journal entries")
            .Produces<JournalEntryPageResponse>()
            .ProducesValidationProblem();
        journals.MapGet("/{id:guid}", GetJournal)
            .WithName("GetJournalEntry")
            .WithSummary("Get a journal entry and its lines")
            .Produces<JournalEntryResponse>()
            .Produces(StatusCodes.Status404NotFound);
        journals.MapPost("/", CreateJournal)
            .WithName("CreateJournalEntry")
            .WithSummary("Create a draft journal entry")
            .Produces<JournalEntryResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        journals.MapPut("/{id:guid}", UpdateJournal)
            .WithName("UpdateJournalEntry")
            .WithSummary("Edit a draft journal entry")
            .Produces<JournalEntryResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        journals.MapPost("/{id:guid}/post", PostJournal)
            .WithName("PostJournalEntry")
            .WithSummary("Validate and post a balanced journal")
            .Produces<JournalEntryResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        journals.MapPost("/{id:guid}/reverse", ReverseJournal)
            .WithName("ReverseJournalEntry")
            .WithSummary("Create a posted reversal for a posted journal")
            .Produces<JournalEntryResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        var reports = endpoints.MapGroup("/api/reports")
            .WithTags("Accounting Reports")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        reports.MapGet("/general-ledger/{accountId:guid}", GetGeneralLedger)
            .WithName("GetGeneralLedger")
            .WithSummary("Get paginated posted journal activity for an account")
            .Produces<GeneralLedgerPageResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();
        reports.MapGet("/trial-balance", GetTrialBalance)
            .WithName("GetTrialBalance")
            .WithSummary("Get account debit and credit balances through the selected date")
            .Produces<TrialBalanceResponse>()
            .ProducesValidationProblem();
        reports.MapGet("/profit-loss", GetProfitLoss)
            .WithName("GetProfitLoss")
            .WithSummary("Get income and expenses for a date range")
            .Produces<ProfitLossResponse>()
            .ProducesValidationProblem();
        reports.MapGet("/balance-sheet", GetBalanceSheet)
            .WithName("GetBalanceSheet")
            .WithSummary("Get asset, liability and equity balances as of a date")
            .Produces<BalanceSheetResponse>()
            .ProducesValidationProblem();

        return endpoints;
    }

    private static async Task<IResult> GetGroups(
        ILedgerAccountService service, CancellationToken ct, bool includeInactive = false) =>
        TypedResults.Ok(await service.GetGroupsAsync(includeInactive, ct));

    private static async Task<IResult> GetGroupsPage(
        string? search, ILedgerAccountService service, CancellationToken ct, int page = 1, int pageSize = 10)
    {
        try { return TypedResults.Ok(await service.GetGroupsPageAsync(search, page, pageSize, ct)); }
        catch (AccountingValidationException exception)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [exception.Message] });
        }
    }

    private static async Task<IResult> GetNextGroupCode(
        Guid parentGroupId, string name, ILedgerAccountService service, CancellationToken ct)
    {
        try { return TypedResults.Ok(await service.GetNextGroupCodeAsync(parentGroupId, name, ct)); }
        catch (AccountingValidationException exception)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [exception.Message] });
        }
    }

    private static async Task<IResult> GetGroup(Guid id, ILedgerAccountService service, CancellationToken ct)
    {
        var group = await service.GetGroupAsync(id, ct);
        return group is null ? TypedResults.NotFound() : TypedResults.Ok(group);
    }

    private static async Task<IResult> CreateGroup(
        CreateAccountGroupRequest request, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        var errors = AccountingRules.ValidateCreateGroup(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var group = await service.CreateGroupAsync(request, ct);
            return TypedResults.Created($"/api/account-groups/{group.Id}", group);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Account group conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid account group", exception.Message, http); }
    }

    private static async Task<IResult> UpdateGroup(
        Guid id, UpdateAccountGroupRequest request, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        var errors = AccountingRules.ValidateUpdateGroup(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var group = await service.UpdateGroupAsync(id, request, ct);
            return group is null ? TypedResults.NotFound() : TypedResults.Ok(group);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Account group conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid account group", exception.Message, http); }
    }

    private static async Task<IResult> DeactivateGroup(
        Guid id, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        try
        {
            var group = await service.DeactivateGroupAsync(id, ct);
            return group is null ? TypedResults.NotFound() : TypedResults.Ok(group);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Account group conflict", exception.Message, http); }
    }

    private static async Task<IResult> GetAccounts(
        string? search, Guid? accountGroupId, AccountClassification? type, bool? isActive,
        ILedgerAccountService service, CancellationToken ct, int page = 1, int pageSize = 10)
    {
        try { return TypedResults.Ok(await service.GetAccountsAsync(search, accountGroupId, type, isActive, page, pageSize, ct)); }
        catch (AccountingValidationException exception) { return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["query"] = [exception.Message] }); }
    }

    private static async Task<IResult> GetAccount(Guid id, ILedgerAccountService service, CancellationToken ct)
    {
        var account = await service.GetAccountAsync(id, ct);
        return account is null ? TypedResults.NotFound() : TypedResults.Ok(account);
    }

    private static async Task<IResult> GetAuditHistory(Guid id, ILedgerAccountService service, CancellationToken ct)
    {
        var history = await service.GetAuditHistoryAsync(id, ct);
        return history is null ? TypedResults.NotFound() : TypedResults.Ok(history);
    }

    private static async Task<IResult> GetNextCode(
        Guid accountGroupId, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        try { return TypedResults.Ok(await service.GetNextCodeAsync(accountGroupId, ct)); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid account group", exception.Message, http); }
    }

    private static async Task<IResult> CreateAccount(
        CreateLedgerAccountRequest request, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        var errors = AccountingRules.ValidateCreateLedger(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var account = await service.CreateAccountAsync(request, ct);
            return TypedResults.Created($"/api/accounts/{account.Id}", account);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Ledger account conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid ledger account", exception.Message, http); }
    }

    private static async Task<IResult> UpdateAccount(
        Guid id, UpdateLedgerAccountRequest request, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        var errors = AccountingRules.ValidateUpdateLedger(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var account = await service.UpdateAccountAsync(id, request, ct);
            return account is null ? TypedResults.NotFound() : TypedResults.Ok(account);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Ledger account conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid ledger account", exception.Message, http); }
    }

    private static async Task<IResult> DeactivateAccount(
        Guid id, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        try
        {
            var account = await service.DeactivateAccountAsync(id, ct);
            return account is null ? TypedResults.NotFound() : TypedResults.Ok(account);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Account cannot be deactivated", exception.Message, http); }
    }

    private static async Task<IResult> ExportAccounts(
        string? search, Guid? accountGroupId, AccountClassification? type, bool? isActive,
        HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        try
        {
            var data = await service.ExportCsvAsync(search, accountGroupId, type, isActive, ct);
            return TypedResults.File(data, "text/csv; charset=utf-8", $"chart-of-accounts-{DateOnly.FromDateTime(DateTime.UtcNow):yyyyMMdd}.csv");
        }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid export filter", exception.Message, http); }
    }

    private static async Task<IResult> PreviewImport(
        LedgerAccountImportRowRequest[] rows, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        try { return TypedResults.Ok(await service.PreviewImportAsync(rows, ct)); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid import", exception.Message, http); }
    }

    private static async Task<IResult> ImportAccounts(
        LedgerAccountImportRowRequest[] rows, HttpContext http, ILedgerAccountService service, CancellationToken ct)
    {
        try
        {
            var result = await service.ImportAsync(rows, ct);
            return TypedResults.Created("/api/accounts", result);
        }
        catch (LedgerAccountImportException exception)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Import validation failed",
                Detail = "No accounts were imported. Correct the listed rows and try again.",
                Instance = http.Request.Path,
            };
            problem.Extensions["preview"] = exception.Preview;
            return TypedResults.Problem(problem);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Import conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid import", exception.Message, http); }
    }

    private static async Task<IResult> GetJournals(
        DateOnly? fromDate, DateOnly? toDate, JournalEntryStatus? status, HttpContext http,
        IJournalService service, CancellationToken ct, int page = 1, int pageSize = 10)
    {
        try { return TypedResults.Ok(await service.GetJournalsAsync(fromDate, toDate, status, page, pageSize, ct)); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid journal query", exception.Message, http); }
    }

    private static async Task<IResult> GetJournal(Guid id, IJournalService service, CancellationToken ct)
    {
        var journal = await service.GetJournalAsync(id, ct);
        return journal is null ? TypedResults.NotFound() : TypedResults.Ok(journal);
    }

    private static async Task<IResult> CreateJournal(
        CreateJournalEntryRequest request, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try
        {
            var journal = await service.CreateDraftAsync(request, ct);
            return TypedResults.Created($"/api/journals/{journal.Id}", journal);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Journal conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid journal", exception.Message, http); }
        catch (UnauthorizedAccessException exception) { return Problem(403, "Branch access denied", exception.Message, http); }
    }

    private static async Task<IResult> UpdateJournal(
        Guid id, UpdateJournalEntryRequest request, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try
        {
            var journal = await service.UpdateDraftAsync(id, request, ct);
            return journal is null ? TypedResults.NotFound() : TypedResults.Ok(journal);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Journal conflict", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid journal", exception.Message, http); }
        catch (UnauthorizedAccessException exception) { return Problem(403, "Branch access denied", exception.Message, http); }
    }

    private static async Task<IResult> PostJournal(
        Guid id, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try
        {
            var journal = await service.PostAsync(id, ct);
            return journal is null ? TypedResults.NotFound() : TypedResults.Ok(journal);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Journal cannot be posted", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid journal", exception.Message, http); }
        catch (UnauthorizedAccessException exception) { return Problem(403, "Branch access denied", exception.Message, http); }
    }

    private static async Task<IResult> ReverseJournal(
        Guid id, ReverseJournalEntryRequest request, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try
        {
            var journal = await service.ReverseAsync(id, request, ct);
            return journal is null ? TypedResults.NotFound() : TypedResults.Created($"/api/journals/{journal.Id}", journal);
        }
        catch (AccountingConflictException exception) { return Problem(409, "Journal cannot be reversed", exception.Message, http); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid reversal", exception.Message, http); }
        catch (UnauthorizedAccessException exception) { return Problem(403, "Branch access denied", exception.Message, http); }
    }

    private static async Task<IResult> GetGeneralLedger(
        Guid accountId, DateOnly fromDate, DateOnly toDate, HttpContext http,
        IJournalService service, CancellationToken ct, int page = 1, int pageSize = 10)
    {
        try
        {
            var ledger = await service.GetGeneralLedgerAsync(accountId, fromDate, toDate, page, pageSize, ct);
            return ledger is null ? TypedResults.NotFound() : TypedResults.Ok(ledger);
        }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid ledger query", exception.Message, http); }
    }

    private static async Task<IResult> GetTrialBalance(
        DateOnly fromDate, DateOnly toDate, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try { return TypedResults.Ok(await service.GetTrialBalanceAsync(fromDate, toDate, ct)); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid Trial Balance period", exception.Message, http); }
    }

    private static async Task<IResult> GetProfitLoss(
        DateOnly fromDate, DateOnly toDate, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try { return TypedResults.Ok(await service.GetProfitLossAsync(fromDate, toDate, ct)); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid Profit and Loss period", exception.Message, http); }
    }

    private static async Task<IResult> GetBalanceSheet(
        DateOnly asOfDate, HttpContext http, IJournalService service, CancellationToken ct)
    {
        try { return TypedResults.Ok(await service.GetBalanceSheetAsync(asOfDate, ct)); }
        catch (AccountingValidationException exception) { return Problem(400, "Invalid Balance Sheet date", exception.Message, http); }
    }

    private static IResult Problem(int status, string title, string detail, HttpContext http) =>
        TypedResults.Problem(statusCode: status, title: title, detail: detail, instance: http.Request.Path);
}
