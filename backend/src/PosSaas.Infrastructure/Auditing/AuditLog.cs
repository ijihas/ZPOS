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

        db.Add(new AuditLogEntry
        {
            TenantId = tenant,
            CreatedByUserId = context.UserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Data = data is null ? null : JsonSerializer.Serialize(data, Json),
        });
    }
}
