// EF Core mappings for plans (seeded), plan prices (seeded) and company subscriptions.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Subscriptions.Domain;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Subscriptions.Infrastructure;

internal sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable("plans", "subscriptions");
        builder.ConfigureEntity();
        builder.Property(e => e.Key).HasMaxLength(32).IsRequired();
        builder.HasIndex(e => e.Key).IsUnique();
        builder.Property(e => e.Name).HasMaxLength(100).IsRequired();
        builder.HasData(PlanCatalogue.Plans);
    }
}

internal sealed class PlanPriceConfiguration : IEntityTypeConfiguration<PlanPrice>
{
    public void Configure(EntityTypeBuilder<PlanPrice> builder)
    {
        builder.ToTable("plan_prices", "subscriptions");
        builder.ConfigureEntity();
        builder.Property(e => e.Currency).HasMaxLength(3).IsRequired();
        builder.Property(e => e.MonthlyPrice).HasPrecision(18, 2);
        builder.HasIndex(e => new { e.PlanId, e.Currency }).IsUnique();
        builder.HasOne<Plan>().WithMany().HasForeignKey(e => e.PlanId).OnDelete(DeleteBehavior.Cascade);
        builder.HasData(PlanCatalogue.Prices);
    }
}

internal sealed class CompanySubscriptionConfiguration : IEntityTypeConfiguration<CompanySubscription>
{
    public void Configure(EntityTypeBuilder<CompanySubscription> builder)
    {
        builder.ToTable("company_subscriptions", "subscriptions");
        builder.ConfigureBase();
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(e => e.TenantId).IsUnique().HasFilter("NOT \"IsDeleted\"").HasDatabaseName("IX_company_subscriptions_one_per_company");
        builder.HasOne<Plan>().WithMany().HasForeignKey(e => e.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.TenantId).OnDelete(DeleteBehavior.Cascade);
    }
}
