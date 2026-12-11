using PosSaas.Accounting.Domain;

namespace PosSaas.Accounting.Application;

public static class AccountingRules
{
    public const int MaximumImportRows = 1000;

    public static Dictionary<string, string[]> ValidateCreateGroup(CreateAccountGroupRequest request)
    {
        var errors = ValidateGroup(request.Code, request.Name, request.ParentGroupId, request.CodePrefix,
            request.LedgerNumberWidth, request.LedgerNumberStep, request.Classification);
        if (request.ParentGroupId is null)
            errors["parentGroupId"] = ["New groups must be created under an existing main account group."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateUpdateGroup(UpdateAccountGroupRequest request)
    {
        var errors = ValidateGroup(null, request.Name, request.ParentGroupId, request.CodePrefix,
            request.LedgerNumberWidth, request.LedgerNumberStep, request.Classification);
        if (request.Code is { } code && (code.Trim().Length > 32
            || code.Any(character => !char.IsLetterOrDigit(character) && character is not ('_' or '-'))))
            errors["code"] = ["Group code must be 32 characters or fewer and contain only letters, numbers, underscores or hyphens."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateGroup(
        string? code,
        string? name,
        Guid? parentGroupId,
        string? codePrefix,
        int numberWidth,
        long numberStep,
        AccountClassification classification)
    {
        var errors = new Dictionary<string, string[]>();
        if (code is not null && (code.Trim().Length > 32
            || code.Any(character => !char.IsLetterOrDigit(character) && character is not ('_' or '-'))))
            errors["code"] = ["Group code must be 32 characters or fewer and contain only letters, numbers, underscores or hyphens."];
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 128)
            errors["name"] = ["Group name is required and must be 128 characters or fewer."];
        if (codePrefix is null || codePrefix.Length > 16 || codePrefix.Any(character => !char.IsLetterOrDigit(character)))
            errors["codePrefix"] = ["Code prefix may contain up to 16 letters or digits."];
        if (numberWidth is < 1 or > 12) errors["ledgerNumberWidth"] = ["Number width must be between 1 and 12."];
        if (numberStep <= 0) errors["ledgerNumberStep"] = ["Number step must be positive."];
        if (!Enum.IsDefined(classification)) errors["classification"] = ["Select a valid account classification."];
        if (parentGroupId == Guid.Empty) errors["parentGroupId"] = ["Select a valid parent group."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateCreateLedger(CreateLedgerAccountRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200)
            errors["name"] = ["Ledger name is required and must be 200 characters or fewer."];
        if (request.AccountGroupId == Guid.Empty) errors["accountGroupId"] = ["Select a valid parent group."];
        if (request.Description?.Length > 512) errors["description"] = ["Description must be 512 characters or fewer."];
        if (request.Code?.Length > 32) errors["code"] = ["Ledger code must be 32 characters or fewer."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateUpdateLedger(UpdateLedgerAccountRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length > 32)
            errors["code"] = ["Ledger code is required and must be 32 characters or fewer."];
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200)
            errors["name"] = ["Ledger name is required and must be 200 characters or fewer."];
        if (request.AccountGroupId == Guid.Empty) errors["accountGroupId"] = ["Select a valid parent group."];
        if (request.Description?.Length > 512) errors["description"] = ["Description must be 512 characters or fewer."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateJournal(
        DateOnly date,
        Guid branchId,
        Guid financialYearId,
        string? description,
        IReadOnlyCollection<JournalLineRequest>? lines,
        bool requireBalanced = false)
    {
        var errors = new Dictionary<string, string[]>();
        if (date == default) errors["entryDate"] = ["Journal date is required."];
        if (branchId == Guid.Empty) errors["branchId"] = ["Select a branch."];
        if (financialYearId == Guid.Empty) errors["financialYearId"] = ["Select a financial year."];
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 512)
            errors["description"] = ["Description is required and must be 512 characters or fewer."];
        if (lines is null || lines.Count < 2) errors["lines"] = ["A journal needs at least two lines."];
        else
        {
            if (lines.Any(line => line.LedgerAccountId == Guid.Empty))
                errors["lines"] = ["Select an account for every journal line."];
            if (lines.Any(line => line.Debit < 0 || line.Credit < 0 || (line.Debit == 0) == (line.Credit == 0)))
                errors["lines"] = ["Each line must contain one positive debit or one positive credit, never both."];
            if (lines.Any(line => line.Debit > 0 && line.Credit > 0))
                errors["lines"] = ["Each line must contain either debit or credit, not both."];
            if (lines.Any(line => line.Description?.Length > 256))
                errors["lines"] = ["Line descriptions must be 256 characters or fewer."];
            if (requireBalanced
                && decimal.Round(lines.Sum(line => line.Debit), 4) != decimal.Round(lines.Sum(line => line.Credit), 4))
                errors["lines"] = ["Journal debits and credits must balance."];
        }
        return errors;
    }

    public static Dictionary<string, string[]> ValidateImport(IReadOnlyCollection<LedgerAccountImportRowRequest>? rows)
    {
        var errors = new Dictionary<string, string[]>();
        if (rows is null || rows.Count == 0) errors["rows"] = ["Choose a file containing ledger rows."];
        else if (rows.Count > MaximumImportRows) errors["rows"] = [$"Import at most {MaximumImportRows} rows at a time."];
        if (rows?.Any(row => row.RowNumber < 1) == true) errors["rows"] = ["Import row numbers must be positive."];
        return errors;
    }
}
