// One audited action (spec 3.9). Company-owned; CreatedByUserId is the actor, Data is a JSON snapshot.
using PosSaas.SharedKernel;

namespace PosSaas.Infrastructure.Auditing;

public sealed class AuditLogEntry : BaseEntity
{
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? Data { get; set; }
}
