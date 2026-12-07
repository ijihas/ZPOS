// Placeholder entity: A laundry ticket: garments received, processed and delivered.
using PosSaas.SharedKernel;

namespace PosSaas.Modules.Laundry.Domain;

public sealed class LaundryOrder : BaseEntity
{
    public string TicketNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? DueAt { get; set; }
}
