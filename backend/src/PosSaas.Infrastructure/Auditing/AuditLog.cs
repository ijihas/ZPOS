// IAuditLog implementation: adds an AuditLogEntry to the shared DbContext so it commits with the audited change.
using System.Text.Json;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;

namespace PosSaas.Infrastructure.Auditing;

internal sealed class AuditLog(AppDbContext db, ITenantContext context) : IAuditLog
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public void Record(string action, string entityType, Guid? entityId, object? data = null, Guid? companyId = null)
    {
        var tenant = companyId ?? context.TenantId;
        if (tenant == Guid.Empty)
            throw new InvalidOperationException($"Audit entry '{action}' needs a company: select one or pass companyId.");

        Add(tenant, context.UserId, action, entityType, entityId, data);
    }

    public void RecordPlatform(string action, string entityType, Guid? entityId, object? data = null, Guid? actorUserId = null) =>
        Add(Guid.Empty, actorUserId ?? context.UserId, action, entityType, entityId, data);

    private void Add(Guid tenant, Guid? actor, string action, string entityType, Guid? entityId, object? data)
    {
        db.Add(new AuditLogEntry
        {
            TenantId = tenant,
            CreatedByUserId = actor,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Data = data is null ? null : JsonSerializer.Serialize(data, Json),
        });
    }
}
