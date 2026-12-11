using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class VoucherSeries : BaseEntity
{
    public Guid BranchId { get; set; }
    public Guid FinancialYearId { get; set; }
    public VoucherType VoucherType { get; set; }
    public string SeriesName { get; set; } = string.Empty;
    public string Prefix { get; set; } = string.Empty;
    public string? Suffix { get; set; }
    public long StartingNumber { get; set; } = 1;
    public long CurrentNumber { get; set; }
    public int NumberLength { get; set; } = 7;
    public bool IsDefault { get; set; }
    public bool AutoGenerateNumber { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
