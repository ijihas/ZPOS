using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record FinancialYearRequest(
    string? Name,
    DateOnly? StartDate,
    DateOnly? EndDate,
    bool IsActive = true,
    bool IsDefault = false,
    bool IsClosed = false);

public sealed record FinancialYearResponse(
    Guid Id,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsActive,
    bool IsDefault,
    bool IsClosed);

public sealed record VoucherBranchResponse(Guid Id, string Name, string? Code, bool IsHeadOffice);

public sealed record VoucherSeriesRequest(
    Guid BranchId,
    Guid FinancialYearId,
    VoucherType VoucherType,
    string SeriesName,
    string Prefix,
    string? Suffix,
    long StartingNumber,
    int NumberLength,
    bool IsDefault,
    bool AutoGenerateNumber,
    bool IsActive);

public sealed record VoucherSeriesResponse(
    Guid Id,
    Guid BranchId,
    string BranchName,
    string? BranchCode,
    Guid FinancialYearId,
    string FinancialYearName,
    VoucherType VoucherType,
    string VoucherTypeName,
    string SeriesName,
    string Prefix,
    string? Suffix,
    long StartingNumber,
    long CurrentNumber,
    long NextNumber,
    int NumberLength,
    bool IsDefault,
    bool AutoGenerateNumber,
    bool IsActive);
