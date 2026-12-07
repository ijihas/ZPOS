// Placeholder entity: A tenant's Zoho CRM connection (OAuth tokens stored elsewhere, encrypted).
using PosSaas.SharedKernel;

namespace PosSaas.Integrations.ZohoCrm.Domain;

public sealed class ZohoCrmConnection : BaseEntity
{
    public string DataCenter { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime? LastSyncedAt { get; set; }
}
