// EF Core mapping for Company (global table, not company-filtered).
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Infrastructure;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("companies", "tenancy");
        builder.ConfigureEntity();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(e => e.Code).IsUnique();
        builder.Property(e => e.Industry).HasMaxLength(32);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.Phone).HasMaxLength(32);
        builder.Property(e => e.Email).HasMaxLength(256);
        builder.Property(e => e.StateCode).HasMaxLength(2);
        builder.Property(e => e.Country).HasMaxLength(2).IsRequired();
        builder.Property(e => e.Currency).HasMaxLength(3).IsRequired();
        builder.Property(e => e.Timezone).HasMaxLength(64).IsRequired();
        builder.Property(e => e.TaxRegistrationNo).HasMaxLength(32);
        builder.Property(e => e.TaxMode).HasConversion<string>().HasMaxLength(16);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(e => e.Status);
        builder.Property(e => e.SuspensionReason).HasMaxLength(500);
        builder.Property(e => e.LogoUrl).HasMaxLength(1024);
        builder.Property(e => e.DefaultLanguage).HasMaxLength(5).IsRequired();
        builder.Property(e => e.ContactPerson).HasMaxLength(200);
        builder.Property(e => e.MobileNumber).HasMaxLength(32);
        builder.Property(e => e.WhatsAppNumber).HasMaxLength(32);
        builder.Property(e => e.EmailAddress).HasMaxLength(320);
        builder.Property(e => e.Website).HasMaxLength(2048);
        builder.Property(e => e.CountryCode).HasMaxLength(2);
        builder.Property(e => e.StateRegion).HasMaxLength(100);
        builder.Property(e => e.City).HasMaxLength(100);
        builder.Property(e => e.AddressLine1).HasMaxLength(200);
        builder.Property(e => e.AddressLine2).HasMaxLength(200);
        builder.Property(e => e.PostalCode).HasMaxLength(32);
        builder.Property(e => e.BaseCurrency).HasMaxLength(3);
        builder.Property(e => e.TaxType).HasMaxLength(16);
        builder.Property(e => e.TaxRegistrationNumber).HasMaxLength(64);
    }
}
