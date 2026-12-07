// EF Core mapping for the audit log (append-only; filtered by company like every BaseEntity).
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Auditing;

namespace PosSaas.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("audit_log", "infra");
        builder.ConfigureBase();
        builder.Property(e => e.Action).HasMaxLength(64).IsRequired();
        builder.Property(e => e.EntityType).HasMaxLength(64).IsRequired();
        builder.Property(e => e.Data).HasColumnType("jsonb");
        builder.HasIndex(e => new { e.TenantId, e.CreatedAt });
    }
}
