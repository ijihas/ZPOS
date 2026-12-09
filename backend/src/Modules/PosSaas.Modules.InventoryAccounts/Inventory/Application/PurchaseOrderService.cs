// Purchase orders (optional, spec 5.12): drafted, then opened (sent to the supplier); invoices import their open
// quantities (Figma "Import from Purchase Order") and close them when everything is received. Orders move no stock.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Numbering;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record SavePurchaseOrderRequest(
    Guid SupplierId, IReadOnlyList<PurchaseLineRequest> Lines, DateTime? Date = null, DateTime? ExpectedDate = null, Guid? BranchId = null,
    bool PricesIncludeTax = false, string? Notes = null);

public sealed record PurchaseOrderResponse(
    Guid Id, string Number, PurchaseOrderStatus Status, Guid BranchId, string BranchName, SupplierRef Supplier, DateTime Date, DateTime? ExpectedDate,
    bool PricesIncludeTax, string? Notes, IReadOnlyList<PurchaseLineResponse> Lines, decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal);

/// <summary>An open order line ready to become an invoice line, with what the line grid shows.</summary>
public sealed record OrderLineForImport(
    Guid PurchaseOrderLineId, Guid ItemId, string ItemCode, string ItemName, string BaseUnit, IReadOnlyList<ItemUnitDto> Units, decimal Available,
    string Unit, decimal Quantity, decimal Rate, Tax.DiscountKind? DiscountKind, decimal DiscountValue, decimal TaxRate);

public sealed record PurchaseOrderListItem(
    Guid Id, string Number, PurchaseOrderStatus Status, DateTime Date, string SupplierName, int LineCount, decimal GrandTotal, decimal OpenQuantity);

public sealed class PurchaseOrderService(AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers, PurchaseLines lines)
{
    public const string DocumentType = "inventory.purchase_order";

    public static readonly Error NotFound = Error.NotFound("purchase_order.not_found", "Purchase order not found.");
    public static readonly Error NotDraft = Error.Conflict("purchase_order.not_draft", "Only draft orders can be changed.");

    public async Task<List<PurchaseOrderListItem>> ListAsync(Guid? supplierId, PurchaseOrderStatus? status, bool openOnly, CancellationToken ct)
    {
        var query = db.Set<PurchaseOrder>().Where(o => context.AllBranches || context.AllowedBranchIds.Contains(o.BranchId));
        if (supplierId is { } s) query = query.Where(o => o.SupplierId == s);
        if (status is { } st) query = query.Where(o => o.Status == st);
        if (openOnly) query = query.Where(o => o.Status == PurchaseOrderStatus.Open);
        return await (from o in query
                      join sp in db.Set<Supplier>() on o.SupplierId equals sp.Id
                      orderby o.Date descending, o.CreatedAt descending
                      select new PurchaseOrderListItem(o.Id, o.Number, o.Status, o.Date, sp.Name, o.Lines.Count, o.GrandTotal,
                          o.Lines.Sum(l => l.Quantity > l.ReceivedQuantity ? l.Quantity - l.ReceivedQuantity : 0m)))
            .Take(200).ToListAsync(ct);
    }

    public async Task<Result<PurchaseOrderResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await LoadAsync(id, ct) is { } order ? await ToResponseAsync(order, ct) : NotFound;

    public async Task<Result<PurchaseOrderResponse>> SaveAsync(Guid? id, SavePurchaseOrderRequest r, CancellationToken ct)
    {
        PurchaseOrder? order;
        if (id is null)
        {
            var branchId = r.BranchId ?? context.BranchId ?? await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);
            if (!context.CanAccessBranch(branchId)) return PurchaseInvoiceService.BranchNotAllowed;
            order = new PurchaseOrder { BranchId = branchId };
        }
        else
        {
            order = await LoadAsync(id.Value, ct);
            if (order is null) return NotFound;
            if (order.Status != PurchaseOrderStatus.Draft) return NotDraft;
        }

        var supplier = await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == r.SupplierId, ct);
        var (items, errors) = await lines.CheckAsync(r.Lines ?? [], ct);
        errors.AddIf(supplier is null, "supplierId", "validation.required").AddIf((r.Lines?.Count ?? 0) == 0, "lines", "validation.no_lines")
            .AddIf(r.Notes?.Length > 1000, "notes", "validation.too_long");
        if (errors.ToError() is { } invalid) return invalid;

        order.SupplierId = supplier!.Id;
        order.Date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        order.ExpectedDate = r.ExpectedDate is { } e ? DateTime.SpecifyKind(e.Date, DateTimeKind.Utc) : null;
        order.PricesIncludeTax = r.PricesIncludeTax;
        order.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();
        foreach (var old in order.Lines.ToList())
        {
            order.Lines.Remove(old);
            db.Remove(old);
        }
        var defaultRate = await lines.DefaultRateAsync(supplier, ct);
        for (var i = 0; i < r.Lines!.Count; i++)
        {
            var line = new PurchaseOrderLine { PurchaseOrderId = order.Id };
            PurchaseLines.Fill(line, r.Lines[i], items[r.Lines[i].ItemId], i + 1, defaultRate);
            order.Lines.Add(line);
        }
        if (await lines.PriceAsync(order, order.Lines, supplier, ct) is { } priceError) return priceError;

        if (id is null)
        {
            order.Number = await numbers.NextAsync(order.BranchId, DocumentType, order.Date, ct);
            db.Add(order);
        }
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(order, ct);
    }

    /// <summary>Draft → Open (sent to the supplier; invoices can now import it), or → Cancelled.</summary>
    public async Task<Result<PurchaseOrderResponse>> SetStatusAsync(Guid id, PurchaseOrderStatus status, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } order) return NotFound;
        var allowed = (order.Status, status) switch
        {
            (PurchaseOrderStatus.Draft, PurchaseOrderStatus.Open) => true,
            (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Open, PurchaseOrderStatus.Cancelled) => !order.Lines.Any(l => l.ReceivedQuantity > 0),
            (PurchaseOrderStatus.Open, PurchaseOrderStatus.Closed) => true,
            _ => false,
        };
        if (!allowed) return Error.Conflict("purchase_order.invalid_status", "The order cannot move to this status.");
        order.Status = status;
        audit.Record(AuditActions.PurchaseOrderStatusChanged, nameof(PurchaseOrder), order.Id, new { order.Number, status });
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(order, ct);
    }

    /// <summary>Lines with what is still to be received, ready to become invoice lines.</summary>
    public async Task<Result<List<OrderLineForImport>>> OpenLinesAsync(Guid id, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } order) return NotFound;
        if (order.Status != PurchaseOrderStatus.Open) return Error.Conflict("purchase_order.not_open", "Only open orders can be imported.");
        var open = order.Lines.OrderBy(l => l.LineNo).Where(l => l.Quantity > l.ReceivedQuantity).ToList();
        var itemIds = open.Select(l => l.ItemId).Distinct().ToList();
        var items = await db.Set<Item>().Include(i => i.Units).Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var stock = await db.Set<ItemStock>().Where(s => s.BranchId == order.BranchId && itemIds.Contains(s.ItemId)).ToDictionaryAsync(s => s.ItemId, s => s.Quantity, ct);
        return open.Where(l => items.ContainsKey(l.ItemId)).Select(l =>
        {
            var item = items[l.ItemId];
            return new OrderLineForImport(l.Id, item.Id, item.Code, item.Name, item.BaseUnit,
                item.Units.OrderBy(u => u.Factor).Select(u => new ItemUnitDto(u.Unit, u.Factor, u.SellingPrice)).ToList(), stock.GetValueOrDefault(item.Id),
                l.Unit, l.Quantity - l.ReceivedQuantity, l.Rate, l.DiscountKind, l.DiscountValue, l.TaxRate);
        }).ToList();
    }

    private Task<PurchaseOrder?> LoadAsync(Guid id, CancellationToken ct) =>
        db.Set<PurchaseOrder>().Include(o => o.Lines).Where(o => context.AllBranches || context.AllowedBranchIds.Contains(o.BranchId))
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    private async Task<PurchaseOrderResponse> ToResponseAsync(PurchaseOrder o, CancellationToken ct)
    {
        var supplier = await db.Set<Supplier>().FirstAsync(s => s.Id == o.SupplierId, ct);
        var branch = await db.Set<Branch>().Where(b => b.Id == o.BranchId).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? "?";
        var itemIds = o.Lines.Select(l => l.ItemId).ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters().Where(i => i.TenantId == context.TenantId).Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        return new PurchaseOrderResponse(o.Id, o.Number, o.Status, o.BranchId, branch,
            new SupplierRef(supplier.Id, supplier.Code, supplier.Name, supplier.TaxNumber, supplier.PaymentTermsDays), o.Date, o.ExpectedDate,
            o.PricesIncludeTax, o.Notes,
            o.Lines.OrderBy(l => l.LineNo).Select(l => PurchaseLines.ToResponse(l, items.GetValueOrDefault(l.ItemId), orderLineId: l.Id, received: l.ReceivedQuantity)).ToList(),
            o.TaxableTotal, o.TaxTotal, o.GrandTotal);
    }
}
