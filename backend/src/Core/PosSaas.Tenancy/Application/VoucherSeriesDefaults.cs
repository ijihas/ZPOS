using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public static class VoucherSeriesDefaults
{
    public static IReadOnlyList<VoucherSeries> CreateForBranch(Guid branchId, Guid financialYearId) =>
        VoucherTypes.All.Select(type => new VoucherSeries
        {
            BranchId = branchId,
            FinancialYearId = financialYearId,
            VoucherType = type.Type,
            SeriesName = "Default",
            Prefix = type.Prefix,
            StartingNumber = 1,
            CurrentNumber = 0,
            NumberLength = 7,
            IsDefault = true,
            AutoGenerateNumber = true,
            IsActive = true,
        }).ToArray();

    public static VoucherSeries CopyToBranch(VoucherSeries source, Guid branchId, Guid financialYearId) => new()
    {
        BranchId = branchId,
        FinancialYearId = financialYearId,
        VoucherType = source.VoucherType,
        SeriesName = source.SeriesName,
        Prefix = source.Prefix,
        Suffix = source.Suffix,
        StartingNumber = source.StartingNumber,
        CurrentNumber = 0,
        NumberLength = source.NumberLength,
        IsDefault = source.IsDefault,
        AutoGenerateNumber = source.AutoGenerateNumber,
        IsActive = source.IsActive,
    };
}
