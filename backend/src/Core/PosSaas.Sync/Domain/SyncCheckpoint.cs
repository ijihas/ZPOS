// Placeholder entity: Last sync position of an offline client device.
using PosSaas.SharedKernel;

namespace PosSaas.Sync.Domain;

public sealed class SyncCheckpoint : BaseEntity
{
    public string DeviceId { get; set; } = string.Empty;
    public long LastVersion { get; set; }
}
