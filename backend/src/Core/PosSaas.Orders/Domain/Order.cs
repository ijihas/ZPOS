// Placeholder entity: A sale/bill produced by the orders & billing engine.
using PosSaas.SharedKernel;

namespace PosSaas.Orders.Domain;

public sealed class Order : BaseEntity
{
    public string Number { get; set; } = string.Empty;
    public Guid? BranchId { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Total { get; set; }
}
