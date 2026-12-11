// EF Core mapping for customers and their addresses (schema "customers").
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Customers.Domain;
using PosSaas.Infrastructure.Persistence.Configurations;

namespace PosSaas.Customers.Infrastructure;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers", "customers");
        builder.ConfigureBase();
        builder.Property(e => e.Code).HasMaxLength(40).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.NameAr).HasMaxLength(200);
        builder.Property(e => e.WhatsApp).HasMaxLength(20);
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(16);
        builder.Property(e => e.Country).HasMaxLength(100);
        builder.Property(e => e.OpeningBalance).HasPrecision(18, 2);
        builder.Property(e => e.IsActive).HasDefaultValue(true);
        builder.Property(e => e.Phone).HasMaxLength(20).IsRequired();
        builder.Property(e => e.AlternatePhone).HasMaxLength(20);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.TaxNumber).HasMaxLength(32);
        builder.Property(e => e.StateCode).HasMaxLength(2);
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.Property(e => e.Tags).HasColumnType("text[]");
        builder.Property(e => e.PreferredLanguage).HasMaxLength(5);
        builder.Property(e => e.CreditLimit).HasPrecision(18, 2);
        builder.Property(e => e.Balance).HasPrecision(18, 2);
        builder.HasIndex(e => new { e.TenantId, e.Phone }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        builder.HasIndex(e => new { e.TenantId, e.Code }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        builder.HasIndex(e => new { e.TenantId, e.Name });
        builder.HasIndex(e => e.Tags).HasMethod("gin");
        builder.HasMany(e => e.Addresses).WithOne().HasForeignKey(a => a.CustomerId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CustomerAddressConfiguration : IEntityTypeConfiguration<CustomerAddress>
{
    public void Configure(EntityTypeBuilder<CustomerAddress> builder)
    {
        builder.ToTable("customer_addresses", "customers");
        builder.ConfigureBase();
        builder.Property(e => e.Label).HasMaxLength(50);
        builder.Property(e => e.Line).HasMaxLength(500).IsRequired();
        builder.Property(e => e.City).HasMaxLength(100);
        builder.Property(e => e.PostalCode).HasMaxLength(16);
    }
}
