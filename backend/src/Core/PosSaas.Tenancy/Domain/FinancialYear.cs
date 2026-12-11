using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class FinancialYear : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; }
    public bool IsClosed { get; set; }
    public Guid? UpdatedByUserId { get; set; }
}
