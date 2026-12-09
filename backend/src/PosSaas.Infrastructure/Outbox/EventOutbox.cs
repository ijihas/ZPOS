// Writes domain events to infra outbox_messages in the caller's unit of work: type name + JSON payload, per company.
using System.Text.Json;
using System.Text.Json.Serialization;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Events;

namespace PosSaas.Infrastructure.Outbox;

internal sealed class EventOutbox(AppDbContext db, ITenantContext context) : IEventOutbox
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public void Add(IDomainEvent domainEvent) => db.OutboxMessages.Add(new OutboxMessage
    {
        Id = domainEvent.EventId,
        TenantId = context.TenantId,
        Type = domainEvent.GetType().FullName ?? domainEvent.GetType().Name,
        Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), Json),
        OccurredAt = domainEvent.OccurredAt,
    });
}
