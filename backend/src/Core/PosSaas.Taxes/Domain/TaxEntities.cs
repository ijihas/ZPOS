using PosSaas.SharedKernel;
using PosSaas.Accounting.Domain;

namespace PosSaas.Taxes.Domain;

public enum TaxType
{
    Vat,
    Gst,
    SalesTax,
    NoTax,
    Other,
}

public enum TaxCalculationType
{
    OutputTax,
    InputTax,
    Adjustment,
    ProfitTax,
    Other,
}

public enum TaxCalculationBase
{
    NetAmount,
    GrossAmount,
    PreviousTax,
    ItemQuantity,
    FixedAmount,
}

public enum ProfitMarginBasis
{
    ProfitOnCost,
    GrossMarginOnSellingPrice,
}

public sealed class TaxMaster : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string CountryCode { get; set; } = string.Empty;
    public TaxType Type { get; set; }
    public bool IsActive { get; set; } = true;
    public List<TaxRateVersion> RateVersions { get; set; } = [];
    public List<TaxCategoryMapping> CategoryMappings { get; set; } = [];
}

public sealed class TaxRateVersion : BaseEntity
{
    public Guid TaxMasterId { get; set; }
    public TaxMaster TaxMaster { get; set; } = null!;
    public decimal Rate { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsInclusive { get; set; }
    public List<TaxCalculationRow> CalculationRows { get; set; } = [];
}

public sealed class TaxCategory : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public List<TaxCategoryMapping> TaxMappings { get; set; } = [];
}

public sealed class TaxCategoryMapping : BaseEntity
{
    public Guid TaxMasterId { get; set; }
    public TaxMaster TaxMaster { get; set; } = null!;
    public Guid TaxCategoryId { get; set; }
    public TaxCategory TaxCategory { get; set; } = null!;
}

public sealed class TaxCalculationRow : BaseEntity
{
    public Guid TaxRateVersionId { get; set; }
    public TaxRateVersion TaxRateVersion { get; set; } = null!;
    public int RowNumber { get; set; }
    public string ComponentName { get; set; } = string.Empty;
    public TaxCalculationType Type { get; set; }
    public Guid? LedgerAccountId { get; set; }
    public LedgerAccount? LedgerAccount { get; set; }
    public string? LegacyAccountCode { get; set; }
    public decimal Percentage { get; set; }
    public TaxCalculationBase CalculationBase { get; set; }
}
