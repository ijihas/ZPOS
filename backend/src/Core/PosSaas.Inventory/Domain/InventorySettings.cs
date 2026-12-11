using PosSaas.SharedKernel;

namespace PosSaas.Inventory.Domain;

public sealed class InventorySettings : BaseEntity
{
    public string SettingsJson { get; set; } = "{}";
    public int Revision { get; set; }
    public Guid? UpdatedByUserId { get; set; }
}

public sealed class InventorySettingsAudit : BaseEntity
{
    public int Revision { get; set; }
    public string Action { get; set; } = string.Empty;
    public Guid? ChangedByUserId { get; set; }
    public string? BeforeJson { get; set; }
    public string AfterJson { get; set; } = "{}";
}
