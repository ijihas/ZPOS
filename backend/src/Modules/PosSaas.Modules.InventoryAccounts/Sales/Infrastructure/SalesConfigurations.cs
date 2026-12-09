// EF Core mappings for sales invoices (schema "sales").
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Modules.InventoryAccounts.Sales.Domain;

namespace PosSaas.Modules.InventoryAccounts.Sales.Infrastructure;

internal sealed class SalesInvoiceConfiguration : IEntityTypeConfiguration<SalesInvoice>
{
    public void Configure(EntityTypeBuilder<SalesInvoice> b)
    {
        b.ToTable("sales_invoices", "sales");
        b.ConfigureBase();
        b.Property(e => e.Number).HasMaxLength(40).IsRequired();
        b.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.CustomerName).HasMaxLength(200).IsRequired();
        b.Property(e => e.CustomerPhone).HasMaxLength(20);
        b.Property(e => e.CustomerTaxNumber).HasMaxLength(32);
        b.Property(e => e.CustomerStateCode).HasMaxLength(2);
        b.Property(e => e.BillDiscountKind).HasConversion<string>().HasMaxLength(8);
        b.Property(e => e.BillDiscountValue).HasPrecision(18, 4);
        b.Property(e => e.Notes).HasMaxLength(1000);
        foreach (var money in new[] { nameof(SalesInvoice.Subtotal), nameof(SalesInvoice.LineDiscountTotal), nameof(SalesInvoice.BillDiscountTotal),
                     nameof(SalesInvoice.TaxableTotal), nameof(SalesInvoice.TaxTotal), nameof(SalesInvoice.GrandTotal), nameof(SalesInvoice.AmountPaid),
                     nameof(SalesInvoice.BalanceDue), nameof(SalesInvoice.CostTotal) })
            b.Property<decimal>(money).HasPrecision(18, 2);
        b.HasIndex(e => new { e.TenantId, e.Number }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasIndex(e => new { e.TenantId, e.Date });
        b.HasIndex(e => new { e.TenantId, e.CustomerId });
        b.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.SalesInvoiceId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(e => e.Payments).WithOne().HasForeignKey(p => p.SalesInvoiceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class SalesInvoiceLineConfiguration : IEntityTypeConfiguration<SalesInvoiceLine>
{
    public void Configure(EntityTypeBuilder<SalesInvoiceLine> b)
    {
        b.ToTable("sales_invoice_lines", "sales");
        b.ConfigureBase();
        b.Property(e => e.Unit).HasMaxLength(10).IsRequired();
        b.Property(e => e.Factor).HasPrecision(18, 4);
        b.Property(e => e.Quantity).HasPrecision(18, 4);
        b.Property(e => e.Rate).HasPrecision(18, 4);
        b.Property(e => e.DiscountKind).HasConversion<string>().HasMaxLength(8);
        b.Property(e => e.DiscountValue).HasPrecision(18, 4);
        b.Property(e => e.TaxRate).HasPrecision(5, 2);
        foreach (var money in new[] { nameof(SalesInvoiceLine.Gross), nameof(SalesInvoiceLine.DiscountAmount), nameof(SalesInvoiceLine.BillDiscountShare),
                     nameof(SalesInvoiceLine.Taxable), nameof(SalesInvoiceLine.TaxAmount), nameof(SalesInvoiceLine.Total), nameof(SalesInvoiceLine.CostValue) })
            b.Property<decimal>(money).HasPrecision(18, 2);
        b.Property(e => e.UnitCost).HasPrecision(18, 4);
    }
}

internal sealed class SalesInvoicePaymentConfiguration : IEntityTypeConfiguration<SalesInvoicePayment>
{
    public void Configure(EntityTypeBuilder<SalesInvoicePayment> b)
    {
        b.ToTable("sales_invoice_payments", "sales");
        b.ConfigureBase();
        b.Property(e => e.MethodName).HasMaxLength(64).IsRequired();
        b.Property(e => e.MethodKind).HasMaxLength(16).IsRequired();
        b.Property(e => e.Amount).HasPrecision(18, 2);
        b.Property(e => e.Reference).HasMaxLength(64);
    }
}
