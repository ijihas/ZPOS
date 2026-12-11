// Shared by purchase orders, invoices and returns: checks each line's item and unit, prices the document with the tax
// engine (the supplier's state decides CGST+SGST or IGST in India) and writes the results onto the lines and totals.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.Tax;
using PosSaas.Tenancy.Application;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

/// <param name="Unit">The item's base unit or one of its alternate units; null = base unit.</param>
/// <param name="TaxRate">Null = the item's rate, else the company default.</param>
public sealed record PurchaseLineRequest(
    Guid ItemId, decimal Quantity, decimal Rate, string? Unit = null, decimal FreeQuantity = 0, Discount? Discount = null, decimal? TaxRate = null,
    Guid? PurchaseOrderLineId = null);

public sealed record PurchaseLineResponse(
    Guid Id, int LineNo, Guid ItemId, string ItemCode, string ItemName, string? ItemNameAr, string Unit, decimal Factor, decimal Quantity,
    decimal FreeQuantity, decimal Rate, DiscountKind? DiscountKind, decimal DiscountValue, decimal TaxRate, decimal Gross, decimal DiscountAmount,
    decimal Taxable, decimal TaxAmount, decimal Total, decimal UnitCost, Guid? PurchaseOrderLineId, decimal ReceivedQuantity);

public sealed class PurchaseLines(AppDbContext db, TaxService tax)
{
    public const int MaxLines = 300;

    /// <summary>Validates the lines' items and units; returns the items by id, or field errors ("lines[2].unit").</summary>
    public async Task<(Dictionary<Guid, Item> Items, ValidationErrors Errors)> CheckAsync(IReadOnlyList<PurchaseLineRequest> lines, CancellationToken ct)
    {
        var errors = new ValidationErrors().AddIf(lines.Count > MaxLines, "lines", "validation.too_many");
        var ids = lines.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.Set<Item>().Include(i => i.Units).Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (!items.TryGetValue(line.ItemId, out var item))
            {
                errors.Add($"lines[{i}].itemId", "validation.invalid_value");
                continue;
            }
            errors
                .AddIf(line.Quantity <= 0, $"lines[{i}].quantity", "validation.must_be_positive")
                .AddIf(line.FreeQuantity < 0, $"lines[{i}].freeQuantity", "validation.must_not_be_negative")
                .AddIf(line.Rate < 0, $"lines[{i}].rate", "validation.must_not_be_negative")
                .AddIf(FactorOf(item, line.Unit) is null, $"lines[{i}].unit", "validation.invalid_value");
        }
        return (items, errors);
    }

    /// <summary>The base units in one <paramref name="unit"/> of the item, or null when the item has no such unit.</summary>
    public static decimal? FactorOf(Item item, string? unit)
    {
        var u = string.IsNullOrWhiteSpace(unit) ? item.BaseUnit : unit.Trim().ToUpperInvariant();
        if (u == item.BaseUnit) return 1m;
        return item.Units.FirstOrDefault(x => x.Unit == u && !x.IsDeleted)?.Factor;
    }

    /// <summary>Prices the lines (tax engine) and fills the line results and document totals. Returns field errors from the engine.</summary>
    public async Task<Error?> PriceAsync<TLine>(PurchaseDocumentBase document, IReadOnlyList<TLine> lines, Supplier supplier, CancellationToken ct)
        where TLine : PurchaseLineBase
    {
        var (context, _) = await tax.DocumentContextAsync(supplier.StateCode, supplier.TaxNumber, document.PricesIncludeTax, ct);
        document.InterState = context.InterState;
        if (lines.Count == 0)
        {
            document.Subtotal = document.DiscountTotal = document.TaxableTotal = document.TaxTotal = document.GrandTotal = 0;
            return null;
        }

        var inputs = lines.Select(l => new TaxLineInput(l.Quantity, l.Rate, l.TaxRate,
            l.DiscountKind is { } kind && l.DiscountValue > 0 ? new Discount(kind, l.DiscountValue) : null)).ToList();
        var result = TaxCalculator.Calculate(inputs, null, context);
        if (result.IsFailure) return result.Error;

        for (var i = 0; i < lines.Count; i++)
        {
            var r = result.Value.Lines[i];
            var line = lines[i];
            line.TaxRate = r.TaxRate;
            line.Gross = r.Gross;
            line.DiscountAmount = r.LineDiscount;
            line.Taxable = r.Taxable;
            line.TaxAmount = r.Tax;
            line.Total = r.Total;
        }
        document.Subtotal = result.Value.Subtotal;
        document.DiscountTotal = result.Value.LineDiscountTotal;
        document.TaxableTotal = result.Value.TaxableTotal;
        document.TaxTotal = result.Value.TaxTotal;
        document.GrandTotal = result.Value.GrandTotal;
        return null;
    }

    /// <summary>The company's default tax rate (lines without their own or the item's rate).</summary>
    public async Task<decimal> DefaultRateAsync(Supplier supplier, CancellationToken ct) =>
        (await tax.DocumentContextAsync(supplier.StateCode, supplier.TaxNumber, false, ct)).DefaultRate;

    /// <summary>Copies a request line onto an entity line (rate defaults: line → item → company).</summary>
    public static void Fill(PurchaseLineBase line, PurchaseLineRequest r, Item item, int lineNo, decimal defaultRate)
    {
        line.LineNo = lineNo;
        line.ItemId = item.Id;
        line.Unit = string.IsNullOrWhiteSpace(r.Unit) ? item.BaseUnit : r.Unit.Trim().ToUpperInvariant();
        line.Factor = FactorOf(item, line.Unit) ?? 1m;
        line.Quantity = StockMath.RoundQuantity(r.Quantity);
        line.Rate = StockMath.RoundCost(r.Rate);
        line.DiscountKind = r.Discount is { Value: > 0 } d ? d.Kind : null;
        line.DiscountValue = r.Discount is { Value: > 0 } d2 ? d2.Value : 0m;
        line.TaxRate = r.TaxRate ?? item.TaxRate ?? defaultRate;
    }

    public static PurchaseLineResponse ToResponse(PurchaseLineBase l, Item? item, decimal freeQuantity = 0, decimal unitCost = 0,
        Guid? orderLineId = null, decimal received = 0) => new(
        l.Id, l.LineNo, l.ItemId, item?.Code ?? "?", item?.Name ?? "?", item?.NameAr, l.Unit, l.Factor, l.Quantity, freeQuantity, l.Rate,
        l.DiscountKind, l.DiscountValue, l.TaxRate, l.Gross, l.DiscountAmount, l.Taxable, l.TaxAmount, l.Total, unitCost, orderLineId, received);
}
