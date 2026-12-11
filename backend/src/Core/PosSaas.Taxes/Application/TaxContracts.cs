using PosSaas.Taxes.Domain;

namespace PosSaas.Taxes.Application;

/// <summary>One calculation component belonging to a tax-rate version.</summary>
public sealed record TaxCalculationRowRequest(
    int RowNumber,
    string ComponentName,
    TaxCalculationType Type,
    Guid? LedgerAccountId,
    decimal Percentage,
    TaxCalculationBase CalculationBase);

/// <summary>Payload for creating a tax master and its first effective rate version.</summary>
public sealed record CreateTaxMasterRequest(
    string Code,
    string Name,
    string CountryCode,
    TaxType Type,
    decimal Rate,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsInclusive,
    bool IsActive,
    Guid[] CategoryIds,
    TaxCalculationRowRequest[] CalculationRows);

/// <summary>Payload for updating a tax master or adding a new rate version.</summary>
public sealed record UpdateTaxMasterRequest(
    string Code,
    string Name,
    string CountryCode,
    TaxType Type,
    decimal Rate,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsInclusive,
    bool IsActive,
    Guid[] CategoryIds,
    TaxCalculationRowRequest[] CalculationRows);

/// <summary>A tax calculation category shown in the tax master form.</summary>
public sealed record TaxCategoryResponse(Guid Id, string Code, string Name, string? Description, bool IsActive);

/// <summary>Payload for adding a company tax category.</summary>
public sealed record CreateTaxCategoryRequest(string Code, string Name, string? Description);

/// <summary>Payload for changing a category label or its active status.</summary>
public sealed record UpdateTaxCategoryRequest(string Name, string? Description, bool IsActive);

/// <summary>Calculation component stored in an effective-dated rate version.</summary>
public sealed record TaxCalculationRowResponse(
    Guid Id,
    int RowNumber,
    string ComponentName,
    TaxCalculationType Type,
    Guid? LedgerAccountId,
    decimal Percentage,
    TaxCalculationBase CalculationBase);

/// <summary>Effective-dated tax configuration returned by the Tax Master API.</summary>
public sealed record TaxRateVersionResponse(
    Guid Id,
    decimal Rate,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsInclusive,
    IReadOnlyList<TaxCalculationRowResponse> CalculationRows);

/// <summary>A tax master together with its rate version applicable to the requested date.</summary>
public sealed record TaxMasterResponse(
    Guid Id,
    string Code,
    string Name,
    string CountryCode,
    TaxType Type,
    bool IsActive,
    IReadOnlyList<Guid> CategoryIds,
    TaxRateVersionResponse? RateVersion);

/// <summary>Request for calculating tax using the version applicable on the transaction date.</summary>
public sealed record CalculateTaxRequest(
    Guid TaxId,
    DateOnly TransactionDate,
    decimal NetAmount,
    decimal GrossAmount,
    decimal ItemQuantity,
    decimal FixedAmount,
    decimal PurchaseCost,
    decimal SellingPrice,
    bool IsEligibleForMarginScheme,
    ProfitMarginBasis ProfitMarginBasis,
    int CurrencyScale = 2);

/// <summary>Calculated tax amount for one component row.</summary>
public sealed record TaxCalculationResultRow(
    int RowNumber,
    string ComponentName,
    TaxCalculationType Type,
    decimal CalculationBase,
    decimal TaxAmount);

/// <summary>Tax calculation result based on a stored tax-rate version.</summary>
public sealed record TaxCalculationResponse(
    Guid TaxId,
    Guid RateVersionId,
    DateOnly TransactionDate,
    decimal TotalTax,
    decimal ProfitAmount,
    decimal ProfitMarginPercentage,
    IReadOnlyList<TaxCalculationResultRow> Rows);

public sealed record TaxCalculationInputRow(
    int RowNumber,
    string ComponentName,
    TaxCalculationType Type,
    decimal Percentage,
    TaxCalculationBase CalculationBase);

public sealed record TaxCalculationInput(
    bool IsInclusive,
    decimal NetAmount,
    decimal GrossAmount,
    decimal ItemQuantity,
    decimal FixedAmount,
    decimal EligibleProfitMargin,
    int CurrencyScale,
    IReadOnlyList<TaxCalculationInputRow> Rows);
