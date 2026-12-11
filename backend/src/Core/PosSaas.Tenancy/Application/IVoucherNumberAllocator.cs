using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record VoucherNumberAllocation(Guid SeriesId, string DocumentNumber, long SequenceNumber);

public interface IVoucherNumberAllocator
{
    Task<VoucherNumberAllocation> AllocateAsync(
        Guid branchId,
        Guid financialYearId,
        VoucherType voucherType,
        Guid? seriesId = null,
        CancellationToken cancellationToken = default);
}
