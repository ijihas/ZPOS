using PosSaas.Taxes.Domain;

namespace PosSaas.Taxes.Application;

public static class TaxMasterRules
{
    public static Dictionary<string, string[]> Validate(CreateTaxMasterRequest request) =>
        ValidateCommon(request.Code, request.Name, request.CountryCode, request.Type, request.Rate,
            request.EffectiveFrom, request.EffectiveTo, request.CategoryIds, request.CalculationRows, request.IsInclusive);

    public static Dictionary<string, string[]> Validate(UpdateTaxMasterRequest request) =>
        ValidateCommon(request.Code, request.Name, request.CountryCode, request.Type, request.Rate,
            request.EffectiveFrom, request.EffectiveTo, request.CategoryIds, request.CalculationRows, request.IsInclusive);

    public static Dictionary<string, string[]> ValidateCategory(CreateTaxCategoryRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Code) || request.Code.Trim().Length > 32)
            errors["code"] = ["Category code is required and must be 32 characters or fewer."];
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 128)
            errors["name"] = ["Category name is required and must be 128 characters or fewer."];
        if (request.Description?.Length > 256)
            errors["description"] = ["Description must be 256 characters or fewer."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateCategory(UpdateTaxCategoryRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 128)
            errors["name"] = ["Category name is required and must be 128 characters or fewer."];
        if (request.Description?.Length > 256)
            errors["description"] = ["Description must be 256 characters or fewer."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateCalculation(CalculateTaxRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.TaxId == Guid.Empty) errors["taxId"] = ["Tax is required."];
        if (request.TransactionDate == default) errors["transactionDate"] = ["Transaction date is required."];
        if (!Enum.IsDefined(request.ProfitMarginBasis)) errors["profitMarginBasis"] = ["Select a valid profit-margin basis."];
        if (request.NetAmount < 0 || request.GrossAmount < 0 || request.ItemQuantity < 0
            || request.FixedAmount < 0 || request.PurchaseCost < 0 || request.SellingPrice < 0)
            errors["amounts"] = ["Amounts and quantities cannot be negative."];
        if (request.CurrencyScale is < 0 or > 6)
            errors["currencyScale"] = ["Currency scale must be between 0 and 6."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidateCommon(
        string? code,
        string? name,
        string? countryCode,
        TaxType type,
        decimal rate,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        IReadOnlyCollection<Guid>? categoryIds,
        IReadOnlyCollection<TaxCalculationRowRequest>? rows,
        bool isInclusive)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 32)
            errors["code"] = ["Tax code is required and must be 32 characters or fewer."];
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 128)
            errors["name"] = ["Tax name is required and must be 128 characters or fewer."];
        if (countryCode is null || countryCode.Trim().Length != 2 || !countryCode.Trim().All(char.IsAsciiLetter))
            errors["countryCode"] = ["Enter a two-letter ISO country code."];
        if (!Enum.IsDefined(type)) errors["type"] = ["Select a valid tax type."];
        if (rate is < 0 or > 100 || type == TaxType.NoTax && rate != 0)
            errors["rate"] = ["Tax rate must be between 0 and 100 percent; No Tax must have a zero rate."];
        if (effectiveFrom == default) errors["effectiveFrom"] = ["Effective From is required."];
        if (effectiveTo is { } end && (effectiveFrom == default || end < effectiveFrom))
            errors["effectiveTo"] = ["Effective To must be on or after Effective From."];
        if (categoryIds is null || categoryIds.Count == 0)
            errors["categoryIds"] = ["Select at least one active tax category."];
        if (rows is null || rows.Count == 0)
            errors["calculationRows"] = ["Add at least one tax calculation row."];
        else
        {
            if (type == TaxType.NoTax && rows.Any(row => row.Percentage != 0m))
                errors["calculationRows"] = ["No Tax calculation rows must have a zero percentage."];
            if (rows.Any(row => row.RowNumber < 1))
                errors["calculationRows"] = ["Calculation row numbers must be positive."];
            else if (rows.Select(row => row.RowNumber).Distinct().Count() != rows.Count)
                errors["calculationRows"] = ["Calculation row numbers must be unique."];
            if (rows.Any(row => string.IsNullOrWhiteSpace(row.ComponentName) || row.ComponentName.Trim().Length > 64))
                errors["calculationRows"] = ["Each component needs a name up to 64 characters."];
            if (rows.Any(row => row.Percentage <= -100 || row.Percentage > 100))
                errors["calculationRows"] = ["Component percentages must be greater than -100 and no more than 100."];
            if (rows.Any(row => !Enum.IsDefined(row.Type) || !Enum.IsDefined(row.CalculationBase)))
                errors["calculationRows"] = ["Calculation rows contain an unsupported type or base."];
            if (rows.Any(row => row.Type is TaxCalculationType.InputTax or TaxCalculationType.OutputTax
                    && (row.LedgerAccountId is null || row.LedgerAccountId == Guid.Empty)))
                errors["calculationRows"] = ["Input and output tax rows require a ledger account."];
        }
        return errors;
    }
}
