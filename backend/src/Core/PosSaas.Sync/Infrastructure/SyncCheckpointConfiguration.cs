// EF Core mapping for SyncCheckpoint.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Sync.Domain;

namespace PosSaas.Sync.Infrastructure;

internal sealed class SyncCheckpointConfiguration : IEntityTypeConfiguration<SyncCheckpoint>
{
    public void Configure(EntityTypeBuilder<SyncCheckpoint> builder)
    {
        builder.ToTable("sync_checkpoints", "sync");
        builder.ConfigureBase();
        builder.Property(e => e.DeviceId).HasMaxLength(128).IsRequired();
    }
}
