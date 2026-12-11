using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class VoucherNumberReservation : BaseEntity
{
    public Guid VoucherSeriesId { get; set; }
    public Guid FinancialYearId { get; set; }
    public VoucherType VoucherType { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public long SequenceNumber { get; set; }
    public Guid? DocumentId { get; set; }
}
