using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PosSaas.Accounting.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;

namespace PosSaas.Accounting.Application;

public sealed partial class LedgerAccountService(AppDbContext db, ITenantContext tenantContext)
    : ILedgerAccountService, ILedgerAccountLookup
{
    private static readonly SeedGroup[] SeedGroups =
    [
        new("ASSET", "Assets", null, AccountClassification.Asset, false, "", 2, 1),
        new("CURRENT_ASSETS", "Current Assets", "ASSET", AccountClassification.Asset, false, "", 2, 1),
        new("CASH_BANK", "Cash & Bank", "CURRENT_ASSETS", AccountClassification.Asset, true, "10", 2, 1),
        new("RECEIVABLES", "Accounts Receivable", "CURRENT_ASSETS", AccountClassification.Asset, true, "11", 2, 1),
        new("INVENTORY", "Inventory", "CURRENT_ASSETS", AccountClassification.Asset, true, "12", 2, 1),
        new("ADVANCES", "Advance Payment", "CURRENT_ASSETS", AccountClassification.Asset, true, "13", 2, 1),
        new("FIXED_ASSETS", "Fixed Assets", "ASSET", AccountClassification.Asset, true, "15", 2, 1),
        new("LIABILITY", "Liabilities", null, AccountClassification.Liability, false, "", 2, 1),
        new("CURRENT_LIABILITIES", "Current Liabilities", "LIABILITY", AccountClassification.Liability, true, "20", 2, 1),
        new("LONG_TERM_LIABILITIES", "Long-term Liabilities", "LIABILITY", AccountClassification.Liability, true, "25", 2, 1),
        new("EQUITY", "Equity", null, AccountClassification.Equity, false, "", 2, 1),
        new("CAPITAL", "Owner's Equity", "EQUITY", AccountClassification.Equity, true, "30", 2, 1),
        new("INCOME", "Income", null, AccountClassification.Income, false, "", 2, 1),
        new("DIRECT_INCOME", "Direct Income", "INCOME", AccountClassification.Income, true, "40", 2, 1),
        new("OTHER_INCOME", "Other Income", "INCOME", AccountClassification.Income, true, "45", 2, 1),
        new("EXPENSE", "Expenses", null, AccountClassification.Expense, false, "", 2, 1),
        new("DIRECT_EXPENSES", "Direct Expenses", "EXPENSE", AccountClassification.Expense, true, "50", 2, 1),
        new("INDIRECT_EXPENSES", "Indirect Expenses", "EXPENSE", AccountClassification.Expense, true, "55", 2, 1),
    ];

    private static readonly (string Name, string Code)[] CashBankLedgers =
    [
        ("Cash", "1000"),
        ("Credit", "1001"),
        ("BenefitPay", "1002"),
        ("Google Pay", "1003"),
    ];

    public async Task<IReadOnlyList<AccountGroupResponse>> GetGroupsAsync(bool includeInactive, CancellationToken ct)
    {
        await EnsureSeedGroupsAsync(ct);
        var groups = await db.Set<AccountGroup>().AsNoTracking()
            .Include(item => item.ParentGroup)
            .OrderBy(item => item.Name)
            .ToListAsync(ct);
        if (!includeInactive)
            groups = groups.Where(item => item.IsActive).ToList();
        return BuildTree(groups);
    }

    public async Task<AccountGroupPageResponse> GetGroupsPageAsync(
        string? search, int page, int pageSize, CancellationToken ct)
    {
        ValidatePaging(search, page, pageSize);
        await EnsureSeedGroupsAsync(ct);
        var normalizedSearch = search?.Trim();
        var matches = db.Set<AccountGroup>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            var pattern = normalizedSearch.ToLowerInvariant();
            matches = matches.Where(group => group.Code.ToLower().Contains(pattern)
                || group.Name.ToLower().Contains(pattern));
        }
        var totalCount = await matches.CountAsync(ct);
        var pageMatches = await matches.OrderBy(item => item.Code).ThenBy(item => item.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        var groupsById = pageMatches.ToDictionary(item => item.Id);
        var parentIds = pageMatches.Where(item => item.ParentGroupId.HasValue)
            .Select(item => item.ParentGroupId!.Value)
            .Distinct()
            .Where(id => !groupsById.ContainsKey(id))
            .ToArray();
        while (parentIds.Length > 0)
        {
            var parents = await db.Set<AccountGroup>().AsNoTracking()
                .Where(item => parentIds.Contains(item.Id))
                .ToListAsync(ct);
            foreach (var parent in parents)
                groupsById.TryAdd(parent.Id, parent);
            parentIds = parents.Where(item => item.ParentGroupId.HasValue)
                .Select(item => item.ParentGroupId!.Value)
                .Distinct()
                .Where(id => !groupsById.ContainsKey(id))
                .ToArray();
        }

        foreach (var group in groupsById.Values)
            if (group.ParentGroupId is { } parentId && groupsById.TryGetValue(parentId, out var parent))
                group.ParentGroup = parent;
        var includedIds = groupsById.Keys.ToArray();
        var groupsWithChildren = (await db.Set<AccountGroup>().AsNoTracking()
            .Where(item => item.ParentGroupId.HasValue && includedIds.Contains(item.ParentGroupId.Value))
            .Select(item => item.ParentGroupId!.Value)
            .Distinct()
            .ToListAsync(ct)).ToHashSet();
        var tree = BuildTree(groupsById.Values.ToArray(), groupsWithChildren);
        return new AccountGroupPageResponse(
            tree,
            page,
            pageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)pageSize));
    }

    public async Task<AccountGroupResponse?> GetGroupAsync(Guid id, CancellationToken ct)
    {
        var groups = await GetGroupsAsync(includeInactive: true, ct);
        return FlattenGroups(groups).FirstOrDefault(group => group.Id == id);
    }

    public async Task<NextAccountGroupCodeResponse> GetNextGroupCodeAsync(
        Guid parentGroupId, string name, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 128)
            throw new AccountingValidationException("Group name is required and must be 128 characters or fewer.");
        var parent = await db.Set<AccountGroup>().FirstOrDefaultAsync(item => item.Id == parentGroupId, ct);
        if (parent is null || !parent.IsActive)
            throw new AccountingValidationException("Select an active parent group in this company.");
        return new NextAccountGroupCodeResponse(
            await AllocateNextGroupCodeAsync(parent, name, ct));
    }

    public async Task<AccountGroupResponse> CreateGroupAsync(CreateAccountGroupRequest request, CancellationToken ct)
    {
        await EnsureSeedGroupsAsync(ct);
        if (request.ParentGroupId is not { } parentId)
            throw new AccountingValidationException("New groups must be created under an existing main account group.");
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var parent = await LockGroupAsync(parentId, ct);
            if (!parent.IsActive)
                throw new AccountingValidationException("Select an active parent group in this company.");
            var name = request.Name.Trim();
            var normalizedName = NormalizeGroupName(name);
            await EnsureGroupNameUniqueAsync(parent.Id, normalizedName, null, ct);
            var code = string.IsNullOrWhiteSpace(request.Code)
                ? await AllocateNextGroupCodeAsync(parent, name, ct)
                : NormalizeCode(request.Code);
            await EnsureGroupCodeUniqueAsync(code, null, ct);
            var codePrefix = CreateLedgerCodePrefix(name);
            var group = new AccountGroup
            {
                Code = code,
                Name = name,
                NormalizedName = normalizedName,
                ParentGroupId = parent.Id,
                ParentGroup = parent,
                Classification = parent.Classification,
                AllowsPosting = request.AllowsPosting,
                IsActive = request.IsActive,
                CodePrefix = string.IsNullOrWhiteSpace(request.CodePrefix) ? codePrefix : request.CodePrefix.Trim().ToUpperInvariant(),
                NextLedgerNumber = 1,
                LedgerNumberWidth = request.LedgerNumberWidth,
                LedgerNumberStep = request.LedgerNumberStep,
            };
            db.Add(group);
            AddGroupAudit(group, "Created", null, GroupSnapshot(group));
            await SaveChangesAsync("Group code or name already exists under this parent.", ct);
            await transaction.CommitAsync(ct);
            return ToResponse(group, group.ParentGroup, [], hasChildren: false);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(ct);
            throw new AccountingConflictException("Group code or name already exists under this parent.");
        }
    }

    public async Task<AccountGroupResponse?> UpdateGroupAsync(
        Guid id, UpdateAccountGroupRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var lockedId = await LockExistingGroupAsync(id, ct);
            if (lockedId is null) return null;
            var group = await db.Set<AccountGroup>().FirstAsync(item => item.Id == lockedId.Value, ct);
            if (group.IsSystemRequired
                && (request.ParentGroupId != group.ParentGroupId
                    || (request.Code is { Length: > 0 } requestedCode
                        && NormalizeCode(requestedCode) != group.Code)))
                throw new AccountingConflictException("System-required account group codes and parents cannot be changed.");
            var parent = request.ParentGroupId is { } parentId
                ? await LockGroupAsync(parentId, ct)
                : null;
            if (parent is null && group.ParentGroupId is not null)
                throw new AccountingValidationException("New groups must remain under an existing main account group.");
            if (parent is not null && !parent.IsActive)
                throw new AccountingValidationException("Select an active parent group in this company.");
            if (parent is not null && await IsAncestorAsync(id, parent.Id, ct))
                throw new AccountingValidationException("Changing this parent would create a circular group hierarchy.");

            var classification = parent?.Classification ?? group.Classification;
            var descendants = await GetDescendantGroupIdsAsync(id, ct);
            if (classification != group.Classification)
            {
                if (await db.Set<LedgerAccount>().AnyAsync(item => descendants.Contains(item.AccountGroupId), ct))
                    throw new AccountingConflictException("Account classification cannot change while dependent ledgers exist.");
                if (await HasPostedTransactionsAsync(descendants, ct))
                    throw new AccountingConflictException("Account classification cannot change after the group has been used in posted journals.");
            }

            var name = request.Name.Trim();
            var normalizedName = NormalizeGroupName(name);
            await EnsureGroupNameUniqueAsync(parent?.Id, normalizedName, id, ct);
            var code = string.IsNullOrWhiteSpace(request.Code) ? group.Code : NormalizeCode(request.Code);
            await EnsureGroupCodeUniqueAsync(code, id, ct);
            if (!request.IsActive)
                await EnsureCanDeactivateGroupAsync(group, descendants, ct);

            var before = GroupSnapshot(group);
            var affectedGroups = await db.Set<AccountGroup>()
                .Where(item => descendants.Contains(item.Id))
                .ToListAsync(ct);
            foreach (var affected in affectedGroups.Where(item => item.Id != id && item.Classification != classification))
            {
                var previous = GroupSnapshot(affected);
                affected.Classification = classification;
                affected.UpdatedByUserId = tenantContext.UserId;
                AddGroupAudit(affected, "ClassificationInherited", previous, GroupSnapshot(affected));
            }
            group.Code = code;
            group.Name = name;
            group.NormalizedName = normalizedName;
            group.ParentGroupId = parent?.Id;
            group.ParentGroup = parent;
            group.Classification = classification;
            group.IsActive = request.IsActive;
            group.UpdatedByUserId = tenantContext.UserId;
            AddGroupAudit(group, request.IsActive ? "Updated" : "Deactivated", before, GroupSnapshot(group));
            await SaveChangesAsync("Group code or name already exists under this parent.", ct);
            await transaction.CommitAsync(ct);
            var hasChildren = await db.Set<AccountGroup>().AnyAsync(item => item.ParentGroupId == id, ct);
            return ToResponse(group, parent, [], hasChildren);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(ct);
            throw new AccountingConflictException("Group code or name already exists under this parent.");
        }
    }

    public async Task<AccountGroupResponse?> DeactivateGroupAsync(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var lockedId = await LockExistingGroupAsync(id, ct);
        if (lockedId is null) return null;
        var group = await db.Set<AccountGroup>().FirstAsync(item => item.Id == lockedId.Value, ct);
        var descendants = await GetDescendantGroupIdsAsync(id, ct);
        await EnsureCanDeactivateGroupAsync(group, descendants, ct);
        var before = GroupSnapshot(group);
        group.IsActive = false;
        group.UpdatedByUserId = tenantContext.UserId;
        AddGroupAudit(group, "Deactivated", before, GroupSnapshot(group));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        await db.Entry(group).Reference(item => item.ParentGroup).LoadAsync(ct);
        var hasChildren = await db.Set<AccountGroup>().AnyAsync(item => item.ParentGroupId == id, ct);
        return ToResponse(group, group.ParentGroup, [], hasChildren);
    }

    public async Task<LedgerAccountPageResponse> GetAccountsAsync(
        string? search,
        Guid? accountGroupId,
        AccountClassification? type,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        ValidatePaging(search, page, pageSize);
        await EnsureSeedGroupsAsync(ct);
        var query = FilterAccounts(search, accountGroupId, type, isActive);
        var totalCount = await query.CountAsync(ct);
        var accounts = await query
            .OrderBy(item => item.Code)
            .ThenBy(item => item.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(item => item.AccountGroup)
            .ToListAsync(ct);
        return new LedgerAccountPageResponse(
            accounts.Select(ToResponse).ToArray(),
            page,
            pageSize,
            totalCount,
            (int)Math.Ceiling(totalCount / (double)pageSize));
    }

    public async Task<LedgerAccountResponse?> GetAccountAsync(Guid id, CancellationToken ct)
    {
        var account = await db.Set<LedgerAccount>().AsNoTracking()
            .Include(item => item.AccountGroup)
            .FirstOrDefaultAsync(item => item.Id == id, ct);
        return account is null ? null : ToResponse(account);
    }

    public async Task<IReadOnlyList<LedgerAccountAuditResponse>?> GetAuditHistoryAsync(Guid id, CancellationToken ct)
    {
        var exists = await db.Set<LedgerAccount>().AnyAsync(item => item.Id == id, ct);
        if (!exists) return null;
        var history = await db.Set<LedgerAccountAudit>().AsNoTracking()
            .Where(item => item.LedgerAccountId == id)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new LedgerAccountAuditResponse(
                item.Id, item.Action, item.ChangedByUserId, item.CreatedAt, item.BeforeJson, item.AfterJson))
            .ToArrayAsync(ct);
        return history;
    }

    public async Task<LedgerAccountResponse> CreateAccountAsync(CreateLedgerAccountRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var group = await LockGroupAsync(request.AccountGroupId, ct);
            EnsurePostingGroup(group);
            var code = string.IsNullOrWhiteSpace(request.Code)
                ? await AllocateNextCodeAsync(group, ct)
                : NormalizeCode(request.Code);
            var name = request.Name.Trim();
            await EnsureLedgerUniqueAsync(code, NormalizeName(name), null, ct);

            var account = new LedgerAccount
            {
                AccountGroupId = group.Id,
                AccountGroup = group,
                Code = code,
                Name = name,
                NormalizedName = NormalizeName(name),
                Description = request.Description?.Trim(),
                IsActive = request.IsActive,
            };
            db.Add(account);
            AddAudit(account, "Created", null, AccountSnapshot(account));
            await SaveChangesAsync("Ledger code or name already exists in this company.", ct);
            await transaction.CommitAsync(ct);
            return ToResponse(account);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(ct);
            throw new AccountingConflictException("Ledger code or name already exists in this company.");
        }
    }

    public async Task<LedgerAccountResponse?> UpdateAccountAsync(
        Guid id, UpdateLedgerAccountRequest request, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var locked = await db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "accounting"."ledger_accounts"
                WHERE "Id" = {id} AND "TenantId" = {tenantContext.TenantId} AND "IsDeleted" = false
                FOR UPDATE
                """).SingleOrDefaultAsync(ct);
            if (locked == Guid.Empty) return null;
            var account = await db.Set<LedgerAccount>().Include(item => item.AccountGroup)
                .FirstOrDefaultAsync(item => item.Id == locked, ct);
            if (account is null) return null;
            var group = await db.Set<AccountGroup>().FirstOrDefaultAsync(item => item.Id == request.AccountGroupId, ct);
            var targetGroup = group ?? throw new AccountingValidationException("The selected parent group is not available in this company.");
            EnsurePostingGroup(targetGroup);
            var newCode = NormalizeCode(request.Code);
            var newName = request.Name.Trim();
            var normalizedName = NormalizeName(newName);
            if (account.IsSystemRequired
                && (newCode != account.Code || normalizedName != account.NormalizedName
                    || targetGroup.Id != account.AccountGroupId))
                throw new AccountingConflictException("System-required ledger account codes, names and groups cannot be changed.");
            await EnsureLedgerUniqueAsync(newCode, normalizedName, id, ct);

            if (targetGroup.Classification != account.AccountGroup.Classification
                && await HasPostedTransactionsAsync([id], ct))
                throw new AccountingConflictException("Account classification cannot change after posted journals exist.");
            if (account.IsActive && !request.IsActive)
                await EnsureCanDeactivateAsync(account, ct);

            var before = AccountSnapshot(account);
            account.Code = newCode;
            account.Name = newName;
            account.NormalizedName = normalizedName;
            account.AccountGroupId = targetGroup.Id;
            account.AccountGroup = targetGroup;
            account.Description = request.Description?.Trim();
            account.IsActive = request.IsActive;
            AddAudit(account, request.IsActive ? "Updated" : "Deactivated", before, AccountSnapshot(account));
            await SaveChangesAsync("Ledger code or name already exists in this company.", ct);
            await transaction.CommitAsync(ct);
            return ToResponse(account);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(ct);
            throw new AccountingConflictException("Ledger code or name already exists in this company.");
        }
    }

    public async Task<LedgerAccountResponse?> DeactivateAccountAsync(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var account = await db.Set<LedgerAccount>().Include(item => item.AccountGroup)
            .FirstOrDefaultAsync(item => item.Id == id, ct);
        if (account is null) return null;
        if (account.IsSystemRequired)
            throw new AccountingConflictException("System-required ledger accounts cannot be deactivated.");
        await EnsureCanDeactivateAsync(account, ct);
        var before = AccountSnapshot(account);
        account.IsActive = false;
        AddAudit(account, "Deactivated", before, AccountSnapshot(account));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToResponse(account);
    }

    public async Task<NextLedgerCodeResponse> GetNextCodeAsync(Guid accountGroupId, CancellationToken ct)
    {
        await EnsureSeedGroupsAsync(ct);
        var group = await db.Set<AccountGroup>().FirstOrDefaultAsync(item => item.Id == accountGroupId, ct);
        EnsurePostingGroup(group);
        return new NextLedgerCodeResponse(await FindAvailableCodeAsync(group!, group!.NextLedgerNumber, ct));
    }

    public async Task<LedgerAccountImportPreviewResponse> PreviewImportAsync(
        IReadOnlyCollection<LedgerAccountImportRowRequest> rows, CancellationToken ct)
    {
        var requestErrors = AccountingRules.ValidateImport(rows);
        if (requestErrors.Count > 0) throw new AccountingValidationException(string.Join(" ", requestErrors.Values.SelectMany(item => item)));
        await EnsureSeedGroupsAsync(ct);
        return await ValidateImportRowsAsync(rows, ct);
    }

    public async Task<LedgerAccountImportPreviewResponse> ImportAsync(
        IReadOnlyCollection<LedgerAccountImportRowRequest> rows, CancellationToken ct)
    {
        var requestErrors = AccountingRules.ValidateImport(rows);
        if (requestErrors.Count > 0) throw new AccountingValidationException(string.Join(" ", requestErrors.Values.SelectMany(item => item)));
        await EnsureSeedGroupsAsync(ct);
        var preview = await ValidateImportRowsAsync(rows, ct);
        if (preview.InvalidRows != 0) throw new LedgerAccountImportException(preview);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var groups = await ResolveImportGroupsAsync(rows, ct);
            foreach (var groupId in groups.Values.Select(item => item.Id).Distinct().Order())
                await LockGroupAsync(groupId, ct);

            var imported = new List<LedgerAccount>();
            foreach (var row in rows.OrderBy(item => item.RowNumber))
            {
                var group = groups[NormalizeGroupName(row.ParentGroup)];
                var code = string.IsNullOrWhiteSpace(row.Code)
                    ? await AllocateNextCodeAsync(group, ct)
                    : NormalizeCode(row.Code);
                var name = row.Name.Trim();
                var active = ParseActiveStatus(row.ActiveStatus);
                var account = new LedgerAccount
                {
                    AccountGroupId = group.Id,
                    AccountGroup = group,
                    Code = code,
                    Name = name,
                    NormalizedName = NormalizeName(name),
                    IsActive = active,
                };
                db.Add(account);
                AddAudit(account, "Imported", null, AccountSnapshot(account));
                imported.Add(account);
            }

            await SaveChangesAsync("An account code or name conflicts with another ledger.", ct);
            await transaction.CommitAsync(ct);
            return new LedgerAccountImportPreviewResponse(
                rows.Count,
                imported.Count,
                0,
                imported.Select((item, index) => new LedgerAccountImportRowResult(
                    rows.OrderBy(row => row.RowNumber).ElementAt(index).RowNumber,
                    item.Code,
                    item.Name,
                    item.AccountGroup.Name,
                    item.AccountGroup.Classification,
                    item.IsActive,
                    [])).ToArray());
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(ct);
            throw new AccountingConflictException("An account code or name conflicts with another ledger. Import was rolled back.");
        }
    }

    public async Task<byte[]> ExportCsvAsync(
        string? search, Guid? accountGroupId, AccountClassification? type, bool? isActive, CancellationToken ct)
    {
        ValidatePaging(search, 1, 100);
        var accounts = await FilterAccounts(search, accountGroupId, type, isActive)
            .OrderBy(item => item.Code)
            .Include(item => item.AccountGroup)
            .ToListAsync(ct);
        var builder = new StringBuilder();
        builder.AppendLine("Ledger Code,Ledger Name,Parent Group,Ledger Type,Active Status");
        foreach (var account in accounts)
        {
            builder.Append(Csv(account.Code)).Append(',')
                .Append(Csv(account.Name)).Append(',')
                .Append(Csv(account.AccountGroup.Name)).Append(',')
                .Append(Csv(account.AccountGroup.Classification.ToString())).Append(',')
                .AppendLine(Csv(account.IsActive ? "Active" : "Inactive"));
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
    }

    public async Task<LedgerAccountLookupResponse?> GetActiveTaxAccountAsync(
        Guid id, TaxAccountRole role, CancellationToken ct)
    {
        var account = await db.Set<LedgerAccount>().AsNoTracking()
            .Include(item => item.AccountGroup)
            .FirstOrDefaultAsync(item => item.Id == id && item.IsActive && item.AccountGroup.IsActive, ct);
        if (account is null) return null;
        var validClassification = role switch
        {
            TaxAccountRole.Input => account.AccountGroup.Classification == AccountClassification.Asset,
            TaxAccountRole.Output => account.AccountGroup.Classification == AccountClassification.Liability,
            _ => true,
        };
        return validClassification
            ? new LedgerAccountLookupResponse(account.Id, account.Code, account.Name, account.AccountGroup.Classification)
            : null;
    }

    private IQueryable<LedgerAccount> FilterAccounts(
        string? search, Guid? accountGroupId, AccountClassification? type, bool? isActive)
    {
        var query = db.Set<LedgerAccount>().AsNoTracking()
            .Where(item => item.AccountGroup.IsActive);
        if (accountGroupId.HasValue) query = query.Where(item => item.AccountGroupId == accountGroupId.Value);
        if (type.HasValue) query = query.Where(item => item.AccountGroup.Classification == type.Value);
        if (isActive.HasValue) query = query.Where(item => item.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = search.Trim().ToLowerInvariant();
            query = query.Where(item => item.Code.ToLower().Contains(pattern)
                || item.Name.ToLower().Contains(pattern)
                || item.AccountGroup.Name.ToLower().Contains(pattern));
        }
        return query;
    }

    private async Task EnsureSeedGroupsAsync(CancellationToken ct)
    {
        if (!tenantContext.HasCompany)
            throw new UnauthorizedAccessException("Select a company before accessing account groups.");
        if (await db.Set<AccountGroup>().AnyAsync(ct))
            return;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var companyId = await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value"
            FROM "tenancy"."companies"
            WHERE "Id" = {tenantContext.TenantId}
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);
        if (companyId == Guid.Empty)
            throw new AccountingValidationException("The selected company could not be found.");

        var existing = await db.Set<AccountGroup>().ToListAsync(ct);
        if (existing.Count > 0)
        {
            await transaction.CommitAsync(ct);
            return;
        }
        var byCode = existing.ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var seed in SeedGroups)
        {
            if (byCode.ContainsKey(seed.Code)) continue;
            var group = new AccountGroup
            {
                Code = seed.Code,
                Name = seed.Name,
                NormalizedName = NormalizeGroupName(seed.Name),
                ParentGroupId = seed.ParentCode is null ? null : byCode[seed.ParentCode].Id,
                Classification = seed.Classification,
                AllowsPosting = seed.AllowsPosting,
                IsSystemRequired = true,
                CodePrefix = seed.CodePrefix,
                LedgerNumberWidth = seed.NumberWidth,
                LedgerNumberStep = seed.NumberStep,
            };
            db.Add(group);
            byCode.Add(group.Code, group);
        }

        var cashGroup = byCode["CASH_BANK"];
        var seededAccounts = await db.Set<LedgerAccount>()
            .Where(item => item.AccountGroupId == cashGroup.Id)
            .Select(item => item.Code)
            .ToListAsync(ct);
        foreach (var (name, code) in CashBankLedgers)
        {
            if (seededAccounts.Contains(code, StringComparer.OrdinalIgnoreCase)) continue;
            var account = new LedgerAccount
            {
                AccountGroupId = cashGroup.Id,
                AccountGroup = cashGroup,
                Code = code,
                Name = name,
                NormalizedName = NormalizeName(name),
                IsSystemRequired = true,
            };
            db.Add(account);
            AddAudit(account, "Seeded", null, AccountSnapshot(account));
        }
        cashGroup.NextLedgerNumber = Math.Max(cashGroup.NextLedgerNumber, 4);
        await SaveChangesAsync("Default account groups or cash ledgers conflict with existing company data.", ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<AccountGroup> LockGroupAsync(Guid id, CancellationToken ct)
    {
        var locked = await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value"
            FROM "accounting"."account_groups"
            WHERE "Id" = {id} AND "TenantId" = {tenantContext.TenantId} AND "IsDeleted" = false
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);
        if (locked == Guid.Empty)
            throw new AccountingValidationException("The selected parent group is not available in this company.");
        return await db.Set<AccountGroup>().FirstAsync(item => item.Id == locked, ct);
    }

    private async Task<Guid?> LockExistingGroupAsync(Guid id, CancellationToken ct)
    {
        var locked = await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value"
            FROM "accounting"."account_groups"
            WHERE "Id" = {id} AND "TenantId" = {tenantContext.TenantId} AND "IsDeleted" = false
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);
        return locked == Guid.Empty ? null : locked;
    }

    private async Task<string> AllocateNextGroupCodeAsync(AccountGroup parent, string name, CancellationToken ct)
    {
        var nameCode = string.Concat(NormalizeGroupName(name)
            .Select(character => char.IsLetterOrDigit(character) ? character : '_'));
        while (nameCode.Contains("__", StringComparison.Ordinal))
            nameCode = nameCode.Replace("__", "_", StringComparison.Ordinal);
        nameCode = nameCode.Trim('_');
        if (nameCode.Length == 0) nameCode = "GROUP";
        var stem = $"{parent.Code}_{nameCode}";
        for (var sequence = 1; ; sequence++)
        {
            var suffix = $"_{sequence.ToString("D2", CultureInfo.InvariantCulture)}";
            var availableStemLength = Math.Max(1, 32 - suffix.Length);
            var candidate = $"{stem[..Math.Min(stem.Length, availableStemLength)].TrimEnd('_')}{suffix}";
            if (!await db.Set<AccountGroup>().AnyAsync(item => item.Code == candidate, ct))
                return candidate;
        }
    }

    private async Task EnsureGroupCodeUniqueAsync(string code, Guid? exceptId, CancellationToken ct)
    {
        if (await db.Set<AccountGroup>().AnyAsync(item => item.Id != exceptId && item.Code == code, ct))
            throw new AccountingConflictException($"Account group code '{code}' already exists.");
    }

    private async Task EnsureGroupNameUniqueAsync(
        Guid? parentGroupId, string normalizedName, Guid? exceptId, CancellationToken ct)
    {
        if (await db.Set<AccountGroup>().AnyAsync(item =>
                item.Id != exceptId && item.ParentGroupId == parentGroupId && item.NormalizedName == normalizedName, ct))
            throw new AccountingConflictException("An account group with this name already exists under the selected parent.");
    }

    private async Task EnsureCanDeactivateGroupAsync(
        AccountGroup group, IReadOnlyCollection<Guid> descendantIds, CancellationToken ct)
    {
        if (group.IsSystemRequired)
            throw new AccountingConflictException("System-required account groups cannot be deactivated.");
        if (await db.Set<AccountGroup>().AnyAsync(item =>
                descendantIds.Contains(item.Id) && item.Id != group.Id && item.IsActive, ct))
            throw new AccountingConflictException("Deactivate active child groups before deactivating this group.");
        if (await db.Set<LedgerAccount>().AnyAsync(item =>
                descendantIds.Contains(item.AccountGroupId) && item.IsActive, ct))
            throw new AccountingConflictException("Deactivate active ledger accounts before deactivating this group.");
        if (await HasPostedTransactionsAsync(descendantIds, ct))
            throw new AccountingConflictException("An account group referenced by posted transactions cannot be deactivated.");
    }

    private async Task<string> AllocateNextCodeAsync(AccountGroup group, CancellationToken ct)
    {
        var code = await FindAvailableCodeAsync(group, group.NextLedgerNumber, ct);
        var usedSequence = group.NextLedgerNumber;
        while (!string.Equals(FormatCode(group, usedSequence), code, StringComparison.OrdinalIgnoreCase))
            usedSequence = checked(usedSequence + group.LedgerNumberStep);
        group.NextLedgerNumber = checked(usedSequence + group.LedgerNumberStep);
        return code;
    }

    private async Task<string> FindAvailableCodeAsync(AccountGroup group, long sequence, CancellationToken ct)
    {
        while (true)
        {
            var code = FormatCode(group, sequence);
            var exists = await db.Set<LedgerAccount>().AnyAsync(item => item.Code == code, ct);
            if (!exists) return code;
            sequence = checked(sequence + group.LedgerNumberStep);
        }
    }

    private async Task EnsureLedgerUniqueAsync(string code, string normalizedName, Guid? exceptId, CancellationToken ct)
    {
        var duplicate = await db.Set<LedgerAccount>().AnyAsync(item =>
            item.Id != exceptId && (item.Code == code || item.NormalizedName == normalizedName), ct);
        if (duplicate) throw new AccountingConflictException("Ledger code and ledger name must be unique within the company.");
    }

    private async Task EnsureCanDeactivateAsync(LedgerAccount account, CancellationToken ct)
    {
        if (account.IsSystemRequired)
            throw new AccountingConflictException("System-required ledger accounts cannot be deactivated.");
        var balance = await db.Set<JournalLine>()
            .Where(line => line.LedgerAccountId == account.Id && line.JournalEntry.Status == JournalEntryStatus.Posted)
            .SumAsync(line => line.Debit - line.Credit, ct);
        if (decimal.Round(balance, 4) != 0m)
            throw new AccountingConflictException("An account with an outstanding posted balance cannot be deactivated.");
    }

    private async Task<bool> HasPostedTransactionsAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken ct) =>
        await db.Set<JournalLine>().AnyAsync(line => groupIds.Contains(line.LedgerAccount.AccountGroupId)
            && line.JournalEntry.Status == JournalEntryStatus.Posted, ct);

    private async Task<List<Guid>> GetDescendantGroupIdsAsync(Guid id, CancellationToken ct)
    {
        var groups = await db.Set<AccountGroup>().AsNoTracking().ToListAsync(ct);
        var ids = new HashSet<Guid> { id };
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var group in groups)
                if (group.ParentGroupId is { } parent && ids.Contains(parent) && ids.Add(group.Id))
                    changed = true;
        }
        return ids.ToList();
    }

    private async Task<bool> IsAncestorAsync(Guid id, Guid? possibleDescendantId, CancellationToken ct)
    {
        if (possibleDescendantId is null) return false;
        var groups = await db.Set<AccountGroup>().AsNoTracking().ToDictionaryAsync(item => item.Id, ct);
        var current = possibleDescendantId;
        var visited = new HashSet<Guid>();
        while (current.HasValue && visited.Add(current.Value) && groups.TryGetValue(current.Value, out var group))
        {
            if (group.Id == id) return true;
            current = group.ParentGroupId;
        }
        return false;
    }

    private async Task<IReadOnlyDictionary<string, AccountGroup>> ResolveImportGroupsAsync(
        IReadOnlyCollection<LedgerAccountImportRowRequest> rows, CancellationToken ct)
    {
        var groups = await db.Set<AccountGroup>().Where(group => group.IsActive && group.AllowsPosting).ToListAsync(ct);
        return groups.SelectMany(group => new[]
            {
                new KeyValuePair<string, AccountGroup>(NormalizeGroupName(group.Name), group),
                new KeyValuePair<string, AccountGroup>(NormalizeGroupName(group.Code), group),
            })
            .GroupBy(item => item.Key)
            .ToDictionary(item => item.Key, item => item.First().Value);
    }

    private async Task<LedgerAccountImportPreviewResponse> ValidateImportRowsAsync(
        IReadOnlyCollection<LedgerAccountImportRowRequest> rows, CancellationToken ct)
    {
        var groups = await db.Set<AccountGroup>().AsNoTracking()
            .Where(item => item.IsActive && item.AllowsPosting)
            .ToListAsync(ct);
        var groupMap = groups.SelectMany(group => new[]
            {
                new KeyValuePair<string, AccountGroup>(NormalizeGroupName(group.Name), group),
                new KeyValuePair<string, AccountGroup>(NormalizeGroupName(group.Code), group),
            })
            .GroupBy(item => item.Key)
            .ToDictionary(group => group.Key, group => group.First().Value);
        var existingCodes = (await db.Set<LedgerAccount>().Select(item => item.Code).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingNames = (await db.Set<LedgerAccount>().Select(item => item.NormalizedName).ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        var results = new List<LedgerAccountImportRowResult>(rows.Count);

        foreach (var row in rows.OrderBy(item => item.RowNumber))
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(row.Name) || row.Name.Trim().Length > 200)
                errors.Add("Ledger name is required and must be 200 characters or fewer.");
            var normalizedGroup = NormalizeGroupName(row.ParentGroup);
            if (!groupMap.TryGetValue(normalizedGroup, out var group))
                errors.Add("Parent group must be an active posting group in this company.");
            var normalizedName = NormalizeName(row.Name ?? string.Empty);
            if (normalizedName.Length > 0 && (existingNames.Contains(normalizedName) || !seenNames.Add(normalizedName)))
                errors.Add("Ledger name already exists in the company or import file.");
            var code = string.IsNullOrWhiteSpace(row.Code) ? null : NormalizeCode(row.Code);
            if (code is { } accountCode && (existingCodes.Contains(accountCode) || !seenCodes.Add(accountCode)))
                errors.Add("Ledger code already exists in the company or import file.");
            AccountClassification? classification = group?.Classification;
            if (group is not null)
            {
                if (!Enum.TryParse<AccountClassification>(row.LedgerType, true, out var parsedType))
                    errors.Add("Ledger type must be Asset, Liability, Equity, Income or Expense.");
                else if (parsedType != group.Classification)
                    errors.Add("Ledger type does not match the selected parent group's classification.");
            }
            if (!TryParseActiveStatus(row.ActiveStatus, out var active))
                errors.Add("Active Status must be Active/Inactive, Yes/No, or True/False.");
            results.Add(new LedgerAccountImportRowResult(
                row.RowNumber, code, row.Name ?? string.Empty, row.ParentGroup, classification,
                TryParseActiveStatus(row.ActiveStatus, out var parsedActive) ? parsedActive : null, errors));
        }
        var invalid = results.Count(item => item.Errors.Count > 0);
        return new LedgerAccountImportPreviewResponse(rows.Count, rows.Count - invalid, invalid, results);
    }

    private static IReadOnlyList<AccountGroupResponse> BuildTree(
        IReadOnlyCollection<AccountGroup> groups, IReadOnlySet<Guid>? groupsWithChildren = null)
    {
        var childrenByParent = groups.Where(item => item.ParentGroupId.HasValue)
            .GroupBy(item => item.ParentGroupId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderBy(item => item.Name).ToArray());
        var childIds = groupsWithChildren ?? groups
            .Where(item => item.ParentGroupId.HasValue)
            .Select(item => item.ParentGroupId!.Value)
            .ToHashSet();
        return groups.Where(item => item.ParentGroupId is null).OrderBy(item => item.Name)
            .Select(group => BuildNode(group, childrenByParent, childIds))
            .ToArray();
    }

    private static AccountGroupResponse BuildNode(
        AccountGroup group,
        IReadOnlyDictionary<Guid, AccountGroup[]> childrenByParent,
        IReadOnlySet<Guid> groupsWithChildren)
    {
        var children = childrenByParent.GetValueOrDefault(group.Id, [])
            .Select(child => BuildNode(child, childrenByParent, groupsWithChildren))
            .ToArray();
        return ToResponse(group, group.ParentGroup, children, groupsWithChildren.Contains(group.Id));
    }

    private static AccountGroupResponse ToResponse(
        AccountGroup group, AccountGroup? parent, IReadOnlyList<AccountGroupResponse> children, bool? hasChildren = null) =>
        new(group.Id, group.Code, group.Name, group.ParentGroupId, parent?.Name,
            group.Classification, group.AllowsPosting, group.IsActive, group.IsSystemRequired,
            group.CodePrefix, group.LedgerNumberWidth, group.LedgerNumberStep, children, hasChildren ?? children.Count > 0);

    private static IEnumerable<AccountGroupResponse> FlattenGroups(IEnumerable<AccountGroupResponse> groups) =>
        groups.SelectMany(group => new[] { group }.Concat(FlattenGroups(group.Children)));

    private static string CreateLedgerCodePrefix(string name)
    {
        var prefix = new string(name.Where(char.IsLetterOrDigit).Take(2).ToArray());
        return (prefix.Length == 0 ? "GR" : prefix).ToUpperInvariant();
    }

    private void AddGroupAudit(AccountGroup group, string action, string? before, string? after) =>
        db.Add(new AccountGroupAudit
        {
            AccountGroup = group,
            AccountGroupId = group.Id,
            Action = action,
            ChangedByUserId = tenantContext.UserId,
            BeforeJson = before,
            AfterJson = after,
        });

    private static string GroupSnapshot(AccountGroup group) =>
        JsonSerializer.Serialize(new
        {
            group.Id,
            group.Code,
            group.Name,
            group.ParentGroupId,
            group.Classification,
            group.AllowsPosting,
            group.IsActive,
        });

    private static LedgerAccountResponse ToResponse(LedgerAccount account) =>
        new(account.Id, account.Code, account.Name, account.AccountGroupId,
            account.AccountGroup.Code, account.AccountGroup.Name, account.AccountGroup.Classification,
            account.IsActive, account.IsSystemRequired, account.Description);

    private static void EnsurePostingGroup(AccountGroup? group)
    {
        if (group is null || !group.IsActive || !group.AllowsPosting)
            throw new AccountingValidationException("Select an active group that accepts ledger accounts.");
    }

    private static void ValidatePaging(string? search, int page, int pageSize)
    {
        if (page < 1 || pageSize is not (10 or 25 or 50 or 100) || search is { Length: > 100 })
            throw new AccountingValidationException("Use page >= 1, page size 10/25/50/100, and a search up to 100 characters.");
    }

    private static string NormalizeCode(string? code) => code!.Trim().ToUpperInvariant();
    private static string NormalizeName(string name) => name.Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();
    private static string NormalizeGroupName(string? name) => (name ?? string.Empty).Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();
    private static string FormatCode(AccountGroup group, long sequence) =>
        $"{group.CodePrefix}{sequence.ToString($"D{group.LedgerNumberWidth}", CultureInfo.InvariantCulture)}";
    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private static bool TryParseActiveStatus(string? value, out bool active)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "active":
            case "yes":
            case "true":
            case "1":
                active = true;
                return true;
            case "inactive":
            case "no":
            case "false":
            case "0":
                active = false;
                return true;
            default:
                active = false;
                return false;
        }
    }

    private static bool ParseActiveStatus(string? value) =>
        TryParseActiveStatus(value, out var active) ? active : throw new AccountingValidationException("Invalid import active status.");

    private void AddAudit(LedgerAccount account, string action, string? before, string? after) =>
        db.Add(new LedgerAccountAudit
        {
            LedgerAccount = account,
            LedgerAccountId = account.Id,
            Action = action,
            ChangedByUserId = tenantContext.UserId,
            BeforeJson = before,
            AfterJson = after,
        });

    private static string AccountSnapshot(LedgerAccount account) =>
        JsonSerializer.Serialize(new
        {
            account.Id,
            account.AccountGroupId,
            account.Code,
            account.Name,
            account.IsActive,
            account.Description,
        });

    private async Task SaveChangesAsync(string conflictMessage, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw new AccountingConflictException(conflictMessage);
        }
    }

    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation };

    private sealed record SeedGroup(
        string Code,
        string Name,
        string? ParentCode,
        AccountClassification Classification,
        bool AllowsPosting,
        string CodePrefix,
        int NumberWidth,
        long NumberStep);
}
