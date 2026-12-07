// EF Core mapping for ZohoCrmConnection.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Integrations.ZohoCrm.Domain;

namespace PosSaas.Integrations.ZohoCrm.Infrastructure;

internal sealed class ZohoCrmConnectionConfiguration : IEntityTypeConfiguration<ZohoCrmConnection>
{
    public void Configure(EntityTypeBuilder<ZohoCrmConnection> builder)
    {
        builder.ToTable("connections", "zoho_crm");
        builder.ConfigureBase();
        builder.Property(e => e.DataCenter).HasMaxLength(16).IsRequired();
    }
}
