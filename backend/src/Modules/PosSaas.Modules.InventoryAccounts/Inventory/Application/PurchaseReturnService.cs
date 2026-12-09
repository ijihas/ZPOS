// Purchase returns (spec 5.12): goods sent back to a supplier. Posting takes the stock out at the current average
// cost (stored on each line), lowers the supplier's balance by the return total and raises PurchaseReturnPosted.
// A return linked to an invoice cannot send back more of an item than that invoice received (less earlier returns).
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Events;
using PosSaas.SharedKernel.Numbering;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record SavePurchaseReturnRequest(
    Guid SupplierId, IReadOnlyList<PurchaseLineRequest> Lines, DateTime? Date = null, Guid? BranchId = null, Guid? PurchaseInvoiceId = null,
    bool PricesIncludeTax = false, string? Reason = null, string? Notes = null);

public sealed record PurchaseReturnResponse(
    Guid Id, string Number, DocumentStatus Status, Guid BranchId, string BranchName, SupplierRef Supplier, DateTime Date, Guid? PurchaseInvoiceId,
    string? PurchaseInvoiceNumber, bool PricesIncludeTax, string? Reason, string? Notes, IReadOnlyList<PurchaseLineResponse> Lines,
    decimal TaxableTotal, decimal TaxTotal, decimal GrandTotal, DateTime? PostedAt,
    // Items that went below zero at the branch when posted (allowed, with a warning).
    IReadOnlyList<Guid> NegativeStockItems);

public sealed record PurchaseReturnListItem(Guid Id, string Number, DocumentStatus Status, DateTime Date, string SupplierName, decimal GrandTotal);

public sealed class PurchaseReturnService(
    AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers, IEventOutbox outbox, PurchaseLines lines, StockLedger ledger)
{
    public const string DocumentType = "inventory.purchase_return";
    public const string Reference = "purchase_return";

    public static readonly Error NotFound = Error.NotFound("purchase_return.not_found", "Purchase return not found.");

    public async Task<List<PurchaseReturnListItem>> ListAsync(Guid? supplierId, CancellationToken ct) =>
        await (from r in db.Set<PurchaseReturn>().Where(r => context.AllBranches || context.AllowedBranchIds.Contains(r.BranchId))
               join s in db.Set<Supplier>() on r.SupplierId equals s.Id
               where supplierId == null || r.SupplierId == supplierId
               orderby r.Date descending, r.CreatedAt descending
               select new PurchaseReturnListItem(r.Id, r.Number, r.Status, r.Date, s.Name, r.GrandTotal)).Take(200).ToListAsync(ct);

    public async Task<Result<PurchaseReturnResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await LoadAsync(id, ct) is { } ret ? await ToResponseAsync(ret, [], ct) : NotFound;

    public async Task<Result<PurchaseReturnResponse>> SaveAsync(Guid? id, SavePurchaseReturnRequest r, CancellationToken ct)
    {
        PurchaseReturn? ret;
        if (id is null)
        {
            var branchId = r.BranchId ?? context.BranchId ?? await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);
            if (!context.CanAccessBranch(branchId)) return PurchaseInvoiceService.BranchNotAllowed;
            ret = new PurchaseReturn { BranchId = branchId };
        }
        else
        {
            ret = await LoadAsync(id.Value, ct);
            if (ret is null) return NotFound;
            if (ret.Status != DocumentStatus.Draft) return PurchaseInvoiceService.ReadOnly;
        }

        var supplier = await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == r.SupplierId, ct);
        var (items, errors) = await lines.CheckAsync(r.Lines ?? [], ct);
        errors.AddIf(supplier is null, "supplierId", "validation.required").AddIf((r.Lines?.Count ?? 0) == 0, "lines", "validation.no_lines")
            .AddIf(r.Reason?.Length > 500, "reason", "validation.too_long");
        if (r.PurchaseInvoiceId is { } invoiceId && !await db.Set<PurchaseInvoice>()
                .AnyAsync(p => p.Id == invoiceId && p.SupplierId == r.SupplierId && p.Status == DocumentStatus.Posted, ct))
            errors.Add("purchaseInvoiceId", "validation.invalid_value");
        if (errors.ToError() is { } invalid) return invalid;

        ret.SupplierId = supplier!.Id;
        ret.Date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        ret.PurchaseInvoiceId = r.PurchaseInvoiceId;
        ret.PricesIncludeTax = r.PricesIncludeTax;
        ret.Reason = string.IsNullOrWhiteSpace(r.Reason) ? null : r.Reason.Trim();
        ret.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();
        foreach (var old in ret.Lines.ToList())
        {
            ret.Lines.Remove(old);
            db.Remove(old);
        }
        var defaultRate = await lines.DefaultRateAsync(supplier, ct);
        for (var i = 0; i < r.Lines!.Count; i++)
        {
            var line = new PurchaseReturnLine { PurchaseReturnId = ret.Id };
            PurchaseLines.Fill(line, r.Lines[i], items[r.Lines[i].ItemId], i + 1, defaultRate);
            ret.Lines.Add(line);
        }
        if (await lines.PriceAsync(ret, ret.Lines, supplier, ct) is { } priceError) return priceError;
        if (id is null)
        {
            ret.Number = await numbers.NextAsync(ret.BranchId, DocumentType, ret.Date, ct);
            db.Add(ret);
        }
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(ret, [], ct);
    }

    public async Task<Result<PurchaseReturnResponse>> PostAsync(Guid id, CancellationToken ct)
    {
        if (await LoadAsync(id, ct) is not { } ret) return NotFound;
        if (ret.Status == DocumentStatus.Posted) return await ToResponseAsync(ret, [], ct);
        if (ret.Status != DocumentStatus.Draft) return PurchaseInvoiceService.ReadOnly;
        if (ret.PurchaseInvoiceId is { } invoiceId && await OverReturnedAsync(ret, invoiceId, ct) is { } over) return over;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var claimed = await db.Database.ExecuteSqlAsync(
            $"""UPDATE inventory.purchase_returns SET "Status" = 'Posting' WHERE "Id" = {ret.Id} AND "Status" = 'Draft'""", ct);
        if (claimed == 0)
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return await LoadAsync(id, ct) is { Status: DocumentStatus.Posted } posted ? await ToResponseAsync(posted, [], ct) : PurchaseInvoiceService.ReadOnly;
        }

        var ordered = ret.Lines.OrderBy(l => l.LineNo).ToList();
        var results = await ledger.ApplyAsync(ordered.Select(l => new StockMove(ret.BranchId, l.ItemId, StockTransactionType.PurchaseReturn,
            -StockMath.RoundQuantity(l.Quantity * l.Factor), null, Reference, ret.Id, ret.Number, ret.Date, ret.Reason)).ToList(), ct);
        for (var i = 0; i < ordered.Count; i++) ordered[i].UnitCost = results[i].UnitCost;

        await db.Database.ExecuteSqlAsync(
            $"""UPDATE inventory.suppliers SET "Balance" = "Balance" - {ret.GrandTotal} WHERE "Id" = {ret.SupplierId}""", ct);
        ret.Status = DocumentStatus.Posted;
        ret.PostedAt = DateTime.UtcNow;
        db.Entry(ret).Property(p => p.Status).IsModified = true;
        var costValue = -results.Sum(r => r.Value);
        outbox.Add(new PurchaseReturnPosted(ret.Id, ret.Number, ret.BranchId, ret.SupplierId, ret.Date, ret.TaxableTotal, ret.TaxTotal, ret.GrandTotal,
            costValue, results.Select(r => new StockLineValue(r.Move.ItemId, r.Move.Quantity, r.UnitCost, r.Value)).ToList()));
        audit.Record(AuditActions.PurchaseReturnPosted, nameof(PurchaseReturn), ret.Id, new { ret.Number, ret.GrandTotal });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ToResponseAsync(ret, results.Where(r => r.WentNegative).Select(r => r.Move.ItemId).Distinct().ToList(), ct);
    }

    /// <summary>Per item, the base quantity returned (with this return) may not exceed what the invoice received.</summary>
    private async Task<Error?> OverReturnedAsync(PurchaseReturn ret, Guid invoiceId, CancellationToken ct)
    {
        var received = (await db.Set<PurchaseInvoiceLine>().Where(l => l.PurchaseInvoiceId == invoiceId).ToListAsync(ct))
            .GroupBy(l => l.ItemId).ToDictionary(g => g.Key, g => g.Sum(l => (l.Quantity + l.FreeQuantity) * l.Factor));
        var earlier = (await (from l in db.Set<PurchaseReturnLine>()
                              join r in db.Set<PurchaseReturn>() on l.PurchaseReturnId equals r.Id
                              where r.PurchaseInvoiceId == invoiceId && r.Status == DocumentStatus.Posted && r.Id != ret.Id
                              select l).ToListAsync(ct))
            .GroupBy(l => l.ItemId).ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity * l.Factor));
        var errors = new ValidationErrors();
        foreach (var line in ret.Lines.OrderBy(l => l.LineNo))
        {
            var thisReturn = ret.Lines.Where(l => l.ItemId == line.ItemId).Sum(l => l.Quantity * l.Factor);
            if (thisReturn + earlier.GetValueOrDefault(line.ItemId) > received.GetValueOrDefault(line.ItemId))
                errors.Add($"lines[{line.LineNo - 1}].quantity", "validation.return_exceeds_received");
        }
        return errors.ToError();
    }

    private Task<PurchaseReturn?> LoadAsync(Guid id, CancellationToken ct) =>
        db.Set<PurchaseReturn>().Include(r => r.Lines).Where(r => context.AllBranches || context.AllowedBranchIds.Contains(r.BranchId))
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    private async Task<PurchaseReturnResponse> ToResponseAsync(PurchaseReturn r, IReadOnlyList<Guid> negative, CancellationToken ct)
    {
        var supplier = await db.Set<Supplier>().FirstAsync(s => s.Id == r.SupplierId, ct);
        var branch = await db.Set<Branch>().Where(b => b.Id == r.BranchId).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? "?";
        var itemIds = r.Lines.Select(l => l.ItemId).ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters().Where(i => i.TenantId == context.TenantId).Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var invoiceNumber = r.PurchaseInvoiceId is { } p ? await db.Set<PurchaseInvoice>().Where(x => x.Id == p).Select(x => x.Number).FirstOrDefaultAsync(ct) : null;
        return new PurchaseReturnResponse(r.Id, r.Number, r.Status, r.BranchId, branch,
            new SupplierRef(supplier.Id, supplier.Code, supplier.Name, supplier.TaxNumber, supplier.PaymentTermsDays), r.Date, r.PurchaseInvoiceId,
            invoiceNumber, r.PricesIncludeTax, r.Reason, r.Notes,
            r.Lines.OrderBy(l => l.LineNo).Select(l => PurchaseLines.ToResponse(l, items.GetValueOrDefault(l.ItemId), unitCost: l.UnitCost)).ToList(),
            r.TaxableTotal, r.TaxTotal, r.GrandTotal, r.PostedAt, negative);
    }
}
