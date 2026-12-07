// A company's state for one catalogue module (TenantId = CompanyId); no row means NotEnabled.
using PosSaas.SharedKernel;

namespace PosSaas.ModuleRegistry.Domain;

public enum ModuleStatus
{
    NotEnabled,
    Active,
    Disabled,
}

public sealed class CompanyModule : BaseEntity
{
    public string ModuleKey { get; set; } = string.Empty;
    public ModuleStatus Status { get; set; } = ModuleStatus.Active;
    public DateTime? EnabledAt { get; set; }
    public Guid? EnabledByUserId { get; set; }
}
