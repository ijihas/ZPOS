// Stages domain events in the transactional outbox (spec 3.5): saved with the change that raised them, dispatched later
// by the outbox worker (Accounts subscribes to inventory postings in Phase 5).
namespace PosSaas.SharedKernel.Events;

public interface IEventOutbox
{
    /// <summary>Adds the event to the current unit of work; nothing is written until SaveChanges.</summary>
    void Add(IDomainEvent domainEvent);
}

/// <summary>Convenience base: a new id and the current UTC time.</summary>
public abstract record DomainEvent : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
