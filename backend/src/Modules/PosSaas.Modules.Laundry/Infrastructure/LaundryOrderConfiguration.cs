// EF Core mapping for LaundryOrder.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Modules.Laundry.Domain;

namespace PosSaas.Modules.Laundry.Infrastructure;

internal sealed class LaundryOrderConfiguration : IEntityTypeConfiguration<LaundryOrder>
{
    public void Configure(EntityTypeBuilder<LaundryOrder> builder)
    {
        builder.ToTable("laundry_orders", "laundry");
        builder.ConfigureBase();
        builder.Property(e => e.TicketNumber).HasMaxLength(32).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(32).IsRequired();
    }
}
