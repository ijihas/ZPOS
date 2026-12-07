// Marker for domain events raised by entities and published via the outbox.
namespace PosSaas.SharedKernel.Events;

public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
}
