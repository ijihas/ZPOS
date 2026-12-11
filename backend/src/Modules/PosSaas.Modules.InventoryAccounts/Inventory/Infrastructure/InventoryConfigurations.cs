// EF Core mappings for the inventory part of Inventory & Accounts (schema "inventory"). Prices are 2 decimals, costs
// and quantities 4 (spec 3.6).
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PosSaas.Infrastructure.Persistence.Configurations;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Infrastructure;

internal static class Precision
{
    public static PropertyBuilder<decimal> Money(this PropertyBuilder<decimal> p) => p.HasPrecision(18, 2);
    public static PropertyBuilder<decimal?> Money(this PropertyBuilder<decimal?> p) => p.HasPrecision(18, 2);
    public static PropertyBuilder<decimal> Cost(this PropertyBuilder<decimal> p) => p.HasPrecision(18, 4);
    public static PropertyBuilder<decimal?> Cost(this PropertyBuilder<decimal?> p) => p.HasPrecision(18, 4);
    public static PropertyBuilder<decimal> Qty(this PropertyBuilder<decimal> p) => p.HasPrecision(18, 4);
    public static PropertyBuilder<decimal> Rate(this PropertyBuilder<decimal> p) => p.HasPrecision(5, 2);
    public static PropertyBuilder<decimal?> Rate(this PropertyBuilder<decimal?> p) => p.HasPrecision(5, 2);
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.Property(e => e.NameAr).HasMaxLength(100);
        b.Property(e => e.IsActive).HasDefaultValue(true);
        b.HasOne<Category>().WithMany().HasForeignKey(e => e.ParentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(e => new { e.TenantId, e.Name }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> b)
    {
        b.ToTable("brands", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.HasIndex(e => new { e.TenantId, e.Name }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> b)
    {
        b.ToTable("items", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Code).HasMaxLength(40).IsRequired();
        b.Property(e => e.Name).HasMaxLength(200).IsRequired();
        b.Property(e => e.NameAr).HasMaxLength(200);
        b.Property(e => e.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.BaseUnit).HasMaxLength(10).IsRequired();
        b.Property(e => e.PurchasePrice).Cost();
        b.Property(e => e.SellingPrice).Money();
        b.Property(e => e.TaxRate).Rate();
        b.Property(e => e.HsnSac).HasMaxLength(16);
        b.Property(e => e.ReorderLevel).Qty();
        b.Property(e => e.ImageUrl).HasMaxLength(1024);
        b.Property(e => e.Location).HasMaxLength(64);
        b.Property(e => e.Description).HasMaxLength(2000);
        b.HasIndex(e => new { e.TenantId, e.Code }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasIndex(e => new { e.TenantId, e.Name });
        b.HasMany(e => e.Barcodes).WithOne().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(e => e.Units).WithOne().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ItemBarcodeConfiguration : IEntityTypeConfiguration<ItemBarcode>
{
    public void Configure(EntityTypeBuilder<ItemBarcode> b)
    {
        b.ToTable("item_barcodes", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Barcode).HasMaxLength(64).IsRequired();
        b.Property(e => e.Unit).HasMaxLength(10);
        b.HasIndex(e => new { e.TenantId, e.Barcode }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}

internal sealed class ItemUnitConfiguration : IEntityTypeConfiguration<ItemUnit>
{
    public void Configure(EntityTypeBuilder<ItemUnit> b)
    {
        b.ToTable("item_units", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Unit).HasMaxLength(10).IsRequired();
        b.Property(e => e.Factor).Qty();
        b.Property(e => e.SellingPrice).Money();
        b.HasIndex(e => new { e.ItemId, e.Unit }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}

internal sealed class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> b)
    {
        b.ToTable("stock_transactions", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.Quantity).Qty();
        b.Property(e => e.UnitCost).Cost();
        b.Property(e => e.Value).Money();
        b.Property(e => e.BalanceQuantity).Qty();
        b.Property(e => e.BalanceAverageCost).Cost();
        b.Property(e => e.ReferenceType).HasMaxLength(32).IsRequired();
        b.Property(e => e.ReferenceNumber).HasMaxLength(40);
        b.Property(e => e.Note).HasMaxLength(500);
        b.HasIndex(e => new { e.TenantId, e.ItemId, e.BranchId, e.Date });
        b.HasIndex(e => new { e.TenantId, e.ReferenceType, e.ReferenceId });
    }
}

internal sealed class ItemStockConfiguration : IEntityTypeConfiguration<ItemStock>
{
    public void Configure(EntityTypeBuilder<ItemStock> b)
    {
        b.ToTable("item_stocks", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Quantity).Qty();
        b.Property(e => e.AverageCost).Cost();
        b.Property(e => e.Value).Money();
        // Plain unique index: the target of the "ensure row" upsert before the row lock.
        b.HasIndex(e => new { e.TenantId, e.BranchId, e.ItemId }).IsUnique().HasDatabaseName("IX_item_stocks_key");
    }
}

internal sealed class StockLocationConfiguration : IEntityTypeConfiguration<StockLocation>
{
    public void Configure(EntityTypeBuilder<StockLocation> b)
    {
        b.ToTable("stock_locations", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Code).HasMaxLength(40).IsRequired();
        b.Property(e => e.Name).HasMaxLength(100).IsRequired();
        b.Property(e => e.Type).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.IsActive).HasDefaultValue(true);
        b.HasIndex(e => new { e.TenantId, e.Code }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasIndex(e => new { e.TenantId, e.BranchId, e.Name }).IsUnique().HasFilter("NOT \"IsDeleted\"");
    }
}

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b)
    {
        b.ToTable("suppliers", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Code).HasMaxLength(40).IsRequired();
        b.Property(e => e.Name).HasMaxLength(200).IsRequired();
        b.Property(e => e.ContactPerson).HasMaxLength(200);
        b.Property(e => e.Phone).HasMaxLength(32);
        b.Property(e => e.Email).HasMaxLength(256);
        b.Property(e => e.Address).HasMaxLength(500);
        b.Property(e => e.TaxNumber).HasMaxLength(32);
        b.Property(e => e.StateCode).HasMaxLength(2);
        b.Property(e => e.OpeningBalance).Money();
        b.Property(e => e.Balance).Money();
        b.HasIndex(e => new { e.TenantId, e.Code }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasIndex(e => new { e.TenantId, e.Name });
    }
}

internal static class PurchaseMapping
{
    public static void Document<T>(EntityTypeBuilder<T> b, string table) where T : PurchaseDocumentBase
    {
        b.ToTable(table, "inventory");
        b.ConfigureBase();
        b.Property(e => e.Number).HasMaxLength(40).IsRequired();
        b.Property(e => e.Notes).HasMaxLength(1000);
        b.Property(e => e.Subtotal).Money();
        b.Property(e => e.DiscountTotal).Money();
        b.Property(e => e.TaxableTotal).Money();
        b.Property(e => e.TaxTotal).Money();
        b.Property(e => e.GrandTotal).Money();
        b.HasIndex(e => new { e.TenantId, e.Number }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasIndex(e => new { e.TenantId, e.SupplierId, e.Date });
    }

    public static void Line<T>(EntityTypeBuilder<T> b, string table) where T : PurchaseLineBase
    {
        b.ToTable(table, "inventory");
        b.ConfigureBase();
        b.Property(e => e.Unit).HasMaxLength(10).IsRequired();
        b.Property(e => e.Factor).Qty();
        b.Property(e => e.Quantity).Qty();
        b.Property(e => e.Rate).Cost();
        b.Property(e => e.DiscountKind).HasConversion<string>().HasMaxLength(8);
        b.Property(e => e.DiscountValue).Cost();
        b.Property(e => e.TaxRate).Rate();
        b.Property(e => e.Gross).Money();
        b.Property(e => e.DiscountAmount).Money();
        b.Property(e => e.Taxable).Money();
        b.Property(e => e.TaxAmount).Money();
        b.Property(e => e.Total).Money();
    }
}

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        PurchaseMapping.Document(b, "purchase_orders");
        b.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        b.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.PurchaseOrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> b)
    {
        PurchaseMapping.Line(b, "purchase_order_lines");
        b.Property(e => e.ReceivedQuantity).Qty();
    }
}

internal sealed class PurchaseInvoiceConfiguration : IEntityTypeConfiguration<PurchaseInvoice>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoice> b)
    {
        PurchaseMapping.Document(b, "purchase_invoices");
        b.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.SupplierInvoiceNumber).HasMaxLength(64).IsRequired();
        b.HasIndex(e => new { e.TenantId, e.SupplierId, e.SupplierInvoiceNumber });
        b.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.PurchaseInvoiceId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PurchaseInvoiceLineConfiguration : IEntityTypeConfiguration<PurchaseInvoiceLine>
{
    public void Configure(EntityTypeBuilder<PurchaseInvoiceLine> b)
    {
        PurchaseMapping.Line(b, "purchase_invoice_lines");
        b.Property(e => e.FreeQuantity).Qty();
        b.Property(e => e.UnitCost).Cost();
    }
}

internal sealed class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturn>
{
    public void Configure(EntityTypeBuilder<PurchaseReturn> b)
    {
        PurchaseMapping.Document(b, "purchase_returns");
        b.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.Reason).HasMaxLength(500);
        b.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.PurchaseReturnId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PurchaseReturnLineConfiguration : IEntityTypeConfiguration<PurchaseReturnLine>
{
    public void Configure(EntityTypeBuilder<PurchaseReturnLine> b)
    {
        PurchaseMapping.Line(b, "purchase_return_lines");
        b.Property(e => e.UnitCost).Cost();
    }
}

internal sealed class DocumentAttachmentConfiguration : IEntityTypeConfiguration<DocumentAttachment>
{
    public void Configure(EntityTypeBuilder<DocumentAttachment> b)
    {
        b.ToTable("document_attachments", "inventory");
        b.ConfigureBase();
        b.Property(e => e.DocumentType).HasMaxLength(32).IsRequired();
        b.Property(e => e.FileName).HasMaxLength(255).IsRequired();
        b.Property(e => e.ContentType).HasMaxLength(128).IsRequired();
        b.Property(e => e.StoragePath).HasMaxLength(512).IsRequired();
        b.HasIndex(e => new { e.TenantId, e.DocumentType, e.DocumentId });
    }
}

internal sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> b)
    {
        b.ToTable("stock_transfers", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Number).HasMaxLength(40).IsRequired();
        b.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.Notes).HasMaxLength(1000);
        b.Property(e => e.TotalValue).Money();
        b.HasIndex(e => new { e.TenantId, e.Number }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.StockTransferId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StockTransferLineConfiguration : IEntityTypeConfiguration<StockTransferLine>
{
    public void Configure(EntityTypeBuilder<StockTransferLine> b)
    {
        b.ToTable("stock_transfer_lines", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Unit).HasMaxLength(10).IsRequired();
        b.Property(e => e.Factor).Qty();
        b.Property(e => e.Quantity).Qty();
        b.Property(e => e.UnitCost).Cost();
        b.Property(e => e.Value).Money();
    }
}

internal sealed class StockAdjustmentConfiguration : IEntityTypeConfiguration<StockAdjustment>
{
    public void Configure(EntityTypeBuilder<StockAdjustment> b)
    {
        b.ToTable("stock_adjustments", "inventory");
        b.ConfigureBase();
        b.Property(e => e.Number).HasMaxLength(40).IsRequired();
        b.Property(e => e.Reason).HasConversion<string>().HasMaxLength(20);
        b.Property(e => e.Status).HasConversion<string>().HasMaxLength(16);
        b.Property(e => e.Notes).HasMaxLength(1000);
        b.Property(e => e.TotalValue).Money();
        b.HasIndex(e => new { e.TenantId, e.Number }).IsUnique().HasFilter("NOT \"IsDeleted\"");
        b.HasMany(e => e.Lines).WithOne().HasForeignKey(l => l.StockAdjustmentId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class StockAdjustmentLineConfiguration : IEntityTypeConfiguration<StockAdjustmentLine>
{
    public void Configure(EntityTypeBuilder<StockAdjustmentLine> b)
    {
        b.ToTable("stock_adjustment_lines", "inventory");
        b.ConfigureBase();
        b.Property(e => e.QuantityChange).Qty();
        b.Property(e => e.UnitCost).Cost();
        b.Property(e => e.Value).Money();
    }
}
