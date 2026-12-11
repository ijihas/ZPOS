// Inventory reports (spec 5.12): stock on hand, valuation by category, stock movement (the ledger with running
// balance), low stock / reorder and the purchase register. Each one is also available as CSV; PDF comes from the
// browser's print view of the report page.
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record StockOnHandRow(
    Guid ItemId, string Code, string Name, string? Category, string BranchName, string Unit, decimal Quantity, decimal AverageCost, decimal Value,
    decimal ReorderLevel, StockState State);

public sealed record ValuationRow(string Category, int Items, decimal Quantity, decimal Value);

public sealed record MovementRow(
    DateTime Date, string ItemCode, string ItemName, string BranchName, StockTransactionType Type, string? Reference, decimal Quantity,
    decimal UnitCost, decimal Value, decimal BalanceQuantity, bool WentNegative);

public sealed record PurchaseRegisterRow(
    DateTime Date, string Number, string SupplierName, string? SupplierTaxNumber, string SupplierInvoiceNumber, string BranchName,
    decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal);

public sealed record SalesRegisterRow(
    DateTime Date, string Number, string CustomerName, string? CustomerTaxNumber, string BranchName, decimal TaxableTotal, decimal TaxTotal,
    decimal GrandTotal, decimal AmountPaid, decimal BalanceDue, decimal CostTotal);

public sealed record ReportFilter(Guid? BranchId = null, Guid? CategoryId = null, Guid? ItemId = null, DateTime? From = null, DateTime? To = null,
    string? Search = null)
{
    /// <summary>Start of the first day (UTC): query dates arrive without a kind and the columns are UTC.</summary>
    public DateTime? FromUtc => From is { } f ? DateTime.SpecifyKind(f.Date, DateTimeKind.Utc) : null;

    /// <summary>Start of the day after the last day (UTC), for "date &lt; to".</summary>
    public DateTime? ToExclusiveUtc => To is { } t ? DateTime.SpecifyKind(t.Date.AddDays(1), DateTimeKind.Utc) : null;
}

public sealed class InventoryReports(AppDbContext db, ITenantContext context)
{
    public const int MaxRows = 10_000;

    public async Task<List<StockOnHandRow>> StockOnHandAsync(ReportFilter f, bool lowOnly, CancellationToken ct)
    {
        var query = from s in db.Set<ItemStock>()
                    join i in db.Set<Item>() on s.ItemId equals i.Id
                    join b in db.Set<Branch>() on s.BranchId equals b.Id
                    join c in db.Set<Category>() on i.CategoryId equals c.Id into cats
                    from c in cats.DefaultIfEmpty()
                    where i.Type == ItemType.Stock && (context.AllBranches || context.AllowedBranchIds.Contains(s.BranchId))
                    select new { s, i, Branch = b.Name, Category = c == null ? null : c.Name };
        if (f.BranchId is { } branch) query = query.Where(x => x.s.BranchId == branch);
        if (f.CategoryId is { } category) query = query.Where(x => x.i.CategoryId == category);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var pattern = $"%{f.Search.Trim().Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(x => EF.Functions.ILike(x.i.Name, pattern) || EF.Functions.ILike(x.i.Code, pattern));
        }
        if (lowOnly) query = query.Where(x => x.s.Quantity <= x.i.ReorderLevel);
        var rows = await query.OrderBy(x => x.i.Name).ThenBy(x => x.Branch).Take(MaxRows).ToListAsync(ct);
        return rows.Select(x => new StockOnHandRow(x.i.Id, x.i.Code, x.i.Name, x.Category, x.Branch, x.i.BaseUnit, x.s.Quantity, x.s.AverageCost, x.s.Value,
            x.i.ReorderLevel, ItemService.StateOf(x.i, x.s.Quantity))).ToList();
    }

    /// <summary>Low stock / reorder: stocked, active items at or below their reorder level (zero and negative included).</summary>
    public async Task<List<StockOnHandRow>> LowStockAsync(ReportFilter f, CancellationToken ct) =>
        (await StockOnHandAsync(f, lowOnly: true, ct)).Where(r => r.ReorderLevel > 0 || r.Quantity <= 0).ToList();

    public async Task<List<ValuationRow>> ValuationAsync(ReportFilter f, CancellationToken ct)
    {
        var rows = await StockOnHandAsync(f, lowOnly: false, ct);
        return rows.GroupBy(r => r.Category ?? "—").OrderBy(g => g.Key)
            .Select(g => new ValuationRow(g.Key, g.Select(r => r.ItemId).Distinct().Count(), g.Sum(r => r.Quantity), g.Sum(r => r.Value))).ToList();
    }

    public async Task<List<MovementRow>> MovementAsync(ReportFilter f, CancellationToken ct)
    {
        var query = from t in db.Set<StockTransaction>()
                    join i in db.Set<Item>() on t.ItemId equals i.Id
                    join b in db.Set<Branch>() on t.BranchId equals b.Id
                    where context.AllBranches || context.AllowedBranchIds.Contains(t.BranchId)
                    select new { t, i, Branch = b.Name };
        if (f.BranchId is { } branch) query = query.Where(x => x.t.BranchId == branch);
        if (f.ItemId is { } item) query = query.Where(x => x.t.ItemId == item);
        if (f.FromUtc is { } from) query = query.Where(x => x.t.Date >= from);
        if (f.ToExclusiveUtc is { } to) query = query.Where(x => x.t.Date < to);
        var rows = await query.OrderBy(x => x.t.Date).ThenBy(x => x.t.CreatedAt).Take(MaxRows).ToListAsync(ct);
        return rows.Select(x => new MovementRow(x.t.Date, x.i.Code, x.i.Name, x.Branch, x.t.Type, x.t.ReferenceNumber, x.t.Quantity, x.t.UnitCost,
            x.t.Value, x.t.BalanceQuantity, x.t.WentNegative)).ToList();
    }

    public async Task<List<PurchaseRegisterRow>> PurchaseRegisterAsync(ReportFilter f, CancellationToken ct)
    {
        var query = from p in db.Set<PurchaseInvoice>()
                    join s in db.Set<Supplier>() on p.SupplierId equals s.Id
                    join b in db.Set<Branch>() on p.BranchId equals b.Id
                    where p.Status == DocumentStatus.Posted && (context.AllBranches || context.AllowedBranchIds.Contains(p.BranchId))
                    select new { p, s, Branch = b.Name };
        if (f.BranchId is { } branch) query = query.Where(x => x.p.BranchId == branch);
        if (f.FromUtc is { } from) query = query.Where(x => x.p.Date >= from);
        if (f.ToExclusiveUtc is { } to) query = query.Where(x => x.p.Date < to);
        var rows = await query.OrderBy(x => x.p.Date).ThenBy(x => x.p.Number).Take(MaxRows).ToListAsync(ct);
        return rows.Select(x => new PurchaseRegisterRow(x.p.Date, x.p.Number, x.s.Name, x.s.TaxNumber, x.p.SupplierInvoiceNumber, x.Branch,
            x.p.TaxableTotal, x.p.TaxTotal, x.p.GrandTotal)).ToList();
    }

    public async Task<List<SalesRegisterRow>> SalesRegisterAsync(ReportFilter f, CancellationToken ct)
    {
        var query = from s in db.Set<Sales.Domain.SalesInvoice>()
                    join b in db.Set<Branch>() on s.BranchId equals b.Id
                    where s.Status == DocumentStatus.Posted && (context.AllBranches || context.AllowedBranchIds.Contains(s.BranchId))
                    select new { s, Branch = b.Name };
        if (f.BranchId is { } branch) query = query.Where(x => x.s.BranchId == branch);
        if (f.FromUtc is { } from) query = query.Where(x => x.s.Date >= from);
        if (f.ToExclusiveUtc is { } to) query = query.Where(x => x.s.Date < to);
        var rows = await query.OrderBy(x => x.s.Date).ThenBy(x => x.s.Number).Take(MaxRows).ToListAsync(ct);
        return rows.Select(x => new SalesRegisterRow(x.s.Date, x.s.Number, x.s.CustomerName, x.s.CustomerTaxNumber, x.Branch, x.s.TaxableTotal,
            x.s.TaxTotal, x.s.GrandTotal, x.s.AmountPaid, x.s.BalanceDue, x.s.CostTotal)).ToList();
    }

    // ---- CSV --------------------------------------------------------------------------------------------------------

    /// <summary>RFC 4180 CSV with a UTF-8 BOM (Excel opens Arabic names correctly); numbers use invariant formatting.</summary>
    public static byte[] Csv<T>(IEnumerable<T> rows, params (string Header, Func<T, object?> Value)[] columns)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', columns.Select(c => Escape(c.Header))));
        foreach (var row in rows) sb.AppendLine(string.Join(',', columns.Select(c => Escape(Format(c.Value(row))))));
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    private static string Format(object? value) => value switch
    {
        null => string.Empty,
        DateTime d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        decimal m => m.ToString(CultureInfo.InvariantCulture),
        bool b => b ? "yes" : "no",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    private static string Escape(string value)
    {
        // Leading = + - @ would run as formulas in spreadsheets: prefix with an apostrophe.
        if (value.Length > 0 && "=+-@".Contains(value[0]) && !decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
            value = "'" + value;
        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
