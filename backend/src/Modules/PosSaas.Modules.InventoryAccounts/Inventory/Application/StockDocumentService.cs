// Stock documents (spec 5.12): transfers between branches at cost (the destination receives at the source's average,
// so the total value is unchanged), adjustments with a reason (damage, expiry, count corrections…) and opening stock
// (typed or imported). Drafts are editable; posting is idempotent and raises an event for Accounts.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Events;
using PosSaas.SharedKernel.Numbering;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record TransferLineRequest(Guid ItemId, decimal Quantity, string? Unit = null);

public sealed record SaveTransferRequest(Guid FromBranchId, Guid ToBranchId, IReadOnlyList<TransferLineRequest> Lines, DateTime? Date = null, string? Notes = null);

public sealed record StockDocLineResponse(
    Guid ItemId, string ItemCode, string ItemName, string Unit, decimal Factor, decimal Quantity, decimal? UnitCost, decimal Value, decimal Available);

public sealed record TransferResponse(
    Guid Id, string Number, DocumentStatus Status, Guid FromBranchId, string FromBranchName, Guid ToBranchId, string ToBranchName, DateTime Date,
    string? Notes, IReadOnlyList<StockDocLineResponse> Lines, decimal TotalValue, DateTime? PostedAt, IReadOnlyList<Guid> NegativeStockItems);

/// <param name="QuantityChange">Signed base units: negative removes stock.</param>
/// <param name="UnitCost">For an increase: cost per base unit; null = the current average.</param>
public sealed record AdjustmentLineRequest(Guid ItemId, decimal QuantityChange, decimal? UnitCost = null);

public sealed record SaveAdjustmentRequest(
    Guid? BranchId, AdjustmentReason Reason, IReadOnlyList<AdjustmentLineRequest> Lines, DateTime? Date = null, string? Notes = null);

public sealed record AdjustmentResponse(
    Guid Id, string Number, DocumentStatus Status, Guid BranchId, string BranchName, DateTime Date, AdjustmentReason Reason, string? Notes,
    IReadOnlyList<StockDocLineResponse> Lines, decimal TotalValue, DateTime? PostedAt, IReadOnlyList<Guid> NegativeStockItems);

public sealed record StockDocListItem(Guid Id, string Number, DocumentStatus Status, DateTime Date, string Description, int LineCount, decimal TotalValue);

/// <param name="ItemId">Or <paramref name="ItemCode"/> (imports use codes).</param>
public sealed record OpeningLineRequest(decimal Quantity, decimal UnitCost, Guid? ItemId = null, string? ItemCode = null);

public sealed record OpeningStockRequest(Guid? BranchId, IReadOnlyList<OpeningLineRequest> Lines, DateTime? Date = null);

public sealed record OpeningStockResult(int Lines, decimal Value);

public sealed class StockDocumentService(
    AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers, IEventOutbox outbox, StockLedger ledger)
{
    public const string TransferType = "inventory.stock_transfer";
    public const string AdjustmentType = "inventory.stock_adjustment";
    public const int MaxLines = 300;
    public const int MaxOpeningLines = 5000;

    public static readonly Error TransferNotFound = Error.NotFound("transfer.not_found", "Stock transfer not found.");
    public static readonly Error AdjustmentNotFound = Error.NotFound("adjustment.not_found", "Stock adjustment not found.");

    // ---- Transfers ------------------------------------------------------------------------------------------------

    public async Task<List<StockDocListItem>> TransfersAsync(CancellationToken ct) =>
        await (from t in db.Set<StockTransfer>().Where(t => context.AllBranches || context.AllowedBranchIds.Contains(t.FromBranchId)
                   || context.AllowedBranchIds.Contains(t.ToBranchId))
               join f in db.Set<Branch>() on t.FromBranchId equals f.Id
               join to in db.Set<Branch>() on t.ToBranchId equals to.Id
               orderby t.Date descending, t.CreatedAt descending
               select new StockDocListItem(t.Id, t.Number, t.Status, t.Date, f.Name + " → " + to.Name, t.Lines.Count, t.TotalValue))
            .Take(200).ToListAsync(ct);

    public async Task<Result<TransferResponse>> TransferAsync(Guid id, CancellationToken ct) =>
        await LoadTransferAsync(id, ct) is { } t ? await ToResponseAsync(t, [], ct) : TransferNotFound;

    public async Task<Result<TransferResponse>> SaveTransferAsync(Guid? id, SaveTransferRequest r, CancellationToken ct)
    {
        StockTransfer? transfer;
        if (id is null) transfer = new StockTransfer();
        else
        {
            transfer = await LoadTransferAsync(id.Value, ct);
            if (transfer is null) return TransferNotFound;
            if (transfer.Status != DocumentStatus.Draft) return PurchaseInvoiceService.ReadOnly;
        }

        var lines = r.Lines ?? [];
        var items = await ItemsAsync(lines.Select(l => l.ItemId), ct);
        var errors = new ValidationErrors()
            .AddIf(r.FromBranchId == r.ToBranchId, "toBranchId", "validation.same_branch")
            .AddIf(!context.CanAccessBranch(r.FromBranchId), "fromBranchId", "validation.invalid_value")
            .AddIf(lines.Count == 0, "lines", "validation.no_lines")
            .AddIf(lines.Count > MaxLines, "lines", "validation.too_many")
            .AddIf(r.Notes?.Length > 1000, "notes", "validation.too_long");
        var branches = await db.Set<Branch>().Where(b => b.Status == BranchStatus.Active).Select(b => b.Id).ToListAsync(ct);
        errors.AddIf(!branches.Contains(r.FromBranchId), "fromBranchId", "validation.invalid_value").AddIf(!branches.Contains(r.ToBranchId), "toBranchId", "validation.invalid_value");
        for (var i = 0; i < lines.Count; i++)
        {
            var ok = items.TryGetValue(lines[i].ItemId, out var item);
            errors.AddIf(!ok || !item!.IsStocked, $"lines[{i}].itemId", "validation.invalid_value")
                .AddIf(lines[i].Quantity <= 0, $"lines[{i}].quantity", "validation.must_be_positive")
                .AddIf(ok && PurchaseLines.FactorOf(item!, lines[i].Unit) is null, $"lines[{i}].unit", "validation.invalid_value");
        }
        if (errors.ToError() is { } invalid) return invalid;

        transfer.FromBranchId = r.FromBranchId;
        transfer.ToBranchId = r.ToBranchId;
        transfer.Date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        transfer.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();
        foreach (var old in transfer.Lines.ToList())
        {
            transfer.Lines.Remove(old);
            db.Remove(old);
        }
        for (var i = 0; i < lines.Count; i++)
        {
            var item = items[lines[i].ItemId];
            var unit = string.IsNullOrWhiteSpace(lines[i].Unit) ? item.BaseUnit : lines[i].Unit!.Trim().ToUpperInvariant();
            transfer.Lines.Add(new StockTransferLine
            {
                StockTransferId = transfer.Id, LineNo = i + 1, ItemId = item.Id, Unit = unit, Factor = PurchaseLines.FactorOf(item, unit)!.Value,
                Quantity = StockMath.RoundQuantity(lines[i].Quantity),
            });
        }
        if (id is null)
        {
            transfer.Number = await numbers.NextAsync(transfer.FromBranchId, TransferType, transfer.Date, ct);
            db.Add(transfer);
        }
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(transfer, [], ct);
    }

    public async Task<Result<TransferResponse>> PostTransferAsync(Guid id, CancellationToken ct)
    {
        if (await LoadTransferAsync(id, ct) is not { } transfer) return TransferNotFound;
        if (transfer.Status == DocumentStatus.Posted) return await ToResponseAsync(transfer, [], ct);
        if (transfer.Status != DocumentStatus.Draft) return PurchaseInvoiceService.ReadOnly;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await ClaimAsync("stock_transfers", transfer.Id, ct))
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return await LoadTransferAsync(id, ct) is { Status: DocumentStatus.Posted } posted ? await ToResponseAsync(posted, [], ct) : PurchaseInvoiceService.ReadOnly;
        }

        var ordered = transfer.Lines.OrderBy(l => l.LineNo).ToList();
        // Out of the source first (at its average), then into the destination at exactly that cost.
        var outs = await ledger.ApplyAsync(ordered.Select(l => new StockMove(transfer.FromBranchId, l.ItemId, StockTransactionType.TransferOut,
            -StockMath.RoundQuantity(l.Quantity * l.Factor), null, "stock_transfer", transfer.Id, transfer.Number, transfer.Date)).ToList(), ct);
        await ledger.ApplyAsync(ordered.Select((l, i) => new StockMove(transfer.ToBranchId, l.ItemId, StockTransactionType.TransferIn,
            StockMath.RoundQuantity(l.Quantity * l.Factor), outs[i].UnitCost, "stock_transfer", transfer.Id, transfer.Number, transfer.Date)).ToList(), ct);
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].UnitCost = outs[i].UnitCost;
            ordered[i].Value = -outs[i].Value;
        }
        transfer.TotalValue = ordered.Sum(l => l.Value);
        transfer.Status = DocumentStatus.Posted;
        transfer.PostedAt = DateTime.UtcNow;
        db.Entry(transfer).Property(t => t.Status).IsModified = true;
        outbox.Add(new StockTransferred(transfer.Id, transfer.Number, transfer.FromBranchId, transfer.ToBranchId, transfer.Date, transfer.TotalValue));
        audit.Record(AuditActions.StockTransferPosted, nameof(StockTransfer), transfer.Id, new { transfer.Number, transfer.TotalValue });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ToResponseAsync(transfer, outs.Where(o => o.WentNegative).Select(o => o.Move.ItemId).Distinct().ToList(), ct);
    }

    // ---- Adjustments ----------------------------------------------------------------------------------------------

    public async Task<List<StockDocListItem>> AdjustmentsAsync(CancellationToken ct) =>
        await (from a in db.Set<StockAdjustment>().Where(a => context.AllBranches || context.AllowedBranchIds.Contains(a.BranchId))
               join b in db.Set<Branch>() on a.BranchId equals b.Id
               orderby a.Date descending, a.CreatedAt descending
               select new StockDocListItem(a.Id, a.Number, a.Status, a.Date, b.Name + " · " + a.Reason.ToString(), a.Lines.Count, a.TotalValue))
            .Take(200).ToListAsync(ct);

    public async Task<Result<AdjustmentResponse>> AdjustmentAsync(Guid id, CancellationToken ct) =>
        await LoadAdjustmentAsync(id, ct) is { } a ? await ToResponseAsync(a, [], ct) : AdjustmentNotFound;

    public async Task<Result<AdjustmentResponse>> SaveAdjustmentAsync(Guid? id, SaveAdjustmentRequest r, CancellationToken ct)
    {
        StockAdjustment? adjustment;
        if (id is null)
        {
            var branchId = r.BranchId ?? context.BranchId ?? await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);
            adjustment = new StockAdjustment { BranchId = branchId };
        }
        else
        {
            adjustment = await LoadAdjustmentAsync(id.Value, ct);
            if (adjustment is null) return AdjustmentNotFound;
            if (adjustment.Status != DocumentStatus.Draft) return PurchaseInvoiceService.ReadOnly;
            if (r.BranchId is { } b) adjustment.BranchId = b;
        }

        var lines = r.Lines ?? [];
        var items = await ItemsAsync(lines.Select(l => l.ItemId), ct);
        var errors = new ValidationErrors()
            .AddIf(!context.CanAccessBranch(adjustment.BranchId) || !await db.Set<Branch>().AnyAsync(b => b.Id == adjustment.BranchId && b.Status == BranchStatus.Active, ct),
                "branchId", "validation.invalid_value")
            .AddIf(!Enum.IsDefined(r.Reason), "reason", "validation.invalid_value")
            .AddIf(lines.Count == 0, "lines", "validation.no_lines")
            .AddIf(lines.Count > MaxLines, "lines", "validation.too_many")
            .AddIf(r.Notes?.Length > 1000, "notes", "validation.too_long");
        for (var i = 0; i < lines.Count; i++)
            errors.AddIf(!items.TryGetValue(lines[i].ItemId, out var item) || !item.IsStocked, $"lines[{i}].itemId", "validation.invalid_value")
                .AddIf(lines[i].QuantityChange == 0, $"lines[{i}].quantityChange", "validation.invalid_value")
                .AddIf(lines[i].UnitCost < 0, $"lines[{i}].unitCost", "validation.must_not_be_negative");
        if (errors.ToError() is { } invalid) return invalid;

        adjustment.Date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        adjustment.Reason = r.Reason;
        adjustment.Notes = string.IsNullOrWhiteSpace(r.Notes) ? null : r.Notes.Trim();
        foreach (var old in adjustment.Lines.ToList())
        {
            adjustment.Lines.Remove(old);
            db.Remove(old);
        }
        for (var i = 0; i < lines.Count; i++)
            adjustment.Lines.Add(new StockAdjustmentLine
            {
                StockAdjustmentId = adjustment.Id, LineNo = i + 1, ItemId = lines[i].ItemId, QuantityChange = StockMath.RoundQuantity(lines[i].QuantityChange),
                UnitCost = lines[i].QuantityChange > 0 && lines[i].UnitCost is { } c ? StockMath.RoundCost(c) : null,
            });
        if (id is null)
        {
            adjustment.Number = await numbers.NextAsync(adjustment.BranchId, AdjustmentType, adjustment.Date, ct);
            db.Add(adjustment);
        }
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(adjustment, [], ct);
    }

    public async Task<Result<AdjustmentResponse>> PostAdjustmentAsync(Guid id, CancellationToken ct)
    {
        if (await LoadAdjustmentAsync(id, ct) is not { } adjustment) return AdjustmentNotFound;
        if (adjustment.Status == DocumentStatus.Posted) return await ToResponseAsync(adjustment, [], ct);
        if (adjustment.Status != DocumentStatus.Draft) return PurchaseInvoiceService.ReadOnly;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (!await ClaimAsync("stock_adjustments", adjustment.Id, ct))
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return await LoadAdjustmentAsync(id, ct) is { Status: DocumentStatus.Posted } posted ? await ToResponseAsync(posted, [], ct) : PurchaseInvoiceService.ReadOnly;
        }

        var ordered = adjustment.Lines.OrderBy(l => l.LineNo).ToList();
        var results = await ledger.ApplyAsync(ordered.Select(l => new StockMove(adjustment.BranchId, l.ItemId, StockTransactionType.Adjustment,
            l.QuantityChange, l.QuantityChange > 0 ? l.UnitCost : null, "stock_adjustment", adjustment.Id, adjustment.Number, adjustment.Date,
            adjustment.Reason.ToString())).ToList(), ct);
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].UnitCost = results[i].UnitCost;
            ordered[i].Value = results[i].Value;
        }
        adjustment.TotalValue = ordered.Sum(l => l.Value);
        adjustment.Status = DocumentStatus.Posted;
        adjustment.PostedAt = DateTime.UtcNow;
        db.Entry(adjustment).Property(a => a.Status).IsModified = true;
        outbox.Add(new StockAdjusted(adjustment.Id, adjustment.Number, adjustment.BranchId, adjustment.Date, adjustment.Reason, adjustment.TotalValue));
        audit.Record(AuditActions.StockAdjustmentPosted, nameof(StockAdjustment), adjustment.Id,
            new { adjustment.Number, adjustment.Reason, adjustment.TotalValue });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return await ToResponseAsync(adjustment, results.Where(r => r.WentNegative).Select(r => r.Move.ItemId).Distinct().ToList(), ct);
    }

    // ---- Opening stock --------------------------------------------------------------------------------------------

    /// <summary>Records opening quantities and costs at a branch (typed or imported by item code); all lines or none.</summary>
    public async Task<Result<OpeningStockResult>> RecordOpeningAsync(OpeningStockRequest r, CancellationToken ct)
    {
        var branchId = r.BranchId ?? context.BranchId ?? await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);
        var lines = r.Lines ?? [];
        var codes = lines.Where(l => l.ItemId is null && l.ItemCode is not null).Select(l => l.ItemCode!.Trim().ToUpperInvariant()).Distinct().ToList();
        var byCode = await db.Set<Item>().Where(i => codes.Contains(i.Code)).ToDictionaryAsync(i => i.Code, ct);
        var ids = lines.Where(l => l.ItemId is not null).Select(l => l.ItemId!.Value).ToList();
        var byId = await db.Set<Item>().Where(i => ids.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);

        var errors = new ValidationErrors()
            .AddIf(!context.CanAccessBranch(branchId) || !await db.Set<Branch>().AnyAsync(b => b.Id == branchId, ct), "branchId", "validation.invalid_value")
            .AddIf(lines.Count == 0, "lines", "validation.no_lines")
            .AddIf(lines.Count > MaxOpeningLines, "lines", "validation.too_many");
        var resolved = new List<(Item Item, OpeningLineRequest Line)>();
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var item = line.ItemId is { } id ? byId.GetValueOrDefault(id) : line.ItemCode is { } code ? byCode.GetValueOrDefault(code.Trim().ToUpperInvariant()) : null;
            errors.AddIf(item is null || !item.IsStocked, $"lines[{i}].item", "validation.unknown_item")
                .AddIf(line.Quantity <= 0, $"lines[{i}].quantity", "validation.must_be_positive")
                .AddIf(line.UnitCost < 0, $"lines[{i}].unitCost", "validation.must_not_be_negative");
            if (item is not null) resolved.Add((item, line));
        }
        if (errors.ToError() is { } invalid) return invalid;

        var date = DateTime.SpecifyKind((r.Date ?? DateTime.UtcNow).Date, DateTimeKind.Utc);
        var batch = Guid.CreateVersion7();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var results = await ledger.ApplyAsync(resolved.Select(x => new StockMove(branchId, x.Item.Id, StockTransactionType.Opening,
            StockMath.RoundQuantity(x.Line.Quantity), StockMath.RoundCost(x.Line.UnitCost), "opening", batch, null, date)).ToList(), ct);
        var value = results.Sum(x => x.Value);
        outbox.Add(new OpeningStockRecorded(branchId, date, value, results.Select(x => new StockLineValue(x.Move.ItemId, x.Move.Quantity, x.UnitCost, x.Value)).ToList()));
        audit.Record(AuditActions.OpeningStockRecorded, "OpeningStock", batch, new { branchId, lines = results.Count, value });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new OpeningStockResult(results.Count, value);
    }

    // ---- helpers --------------------------------------------------------------------------------------------------

    /// <summary>Moves a draft to Posting with one UPDATE; false when another request got there first.</summary>
    private async Task<bool> ClaimAsync(string table, Guid id, CancellationToken ct) =>
        table switch
        {
            "stock_transfers" => await db.Database.ExecuteSqlAsync(
                $"""UPDATE inventory.stock_transfers SET "Status" = 'Posting' WHERE "Id" = {id} AND "Status" = 'Draft'""", ct),
            "stock_adjustments" => await db.Database.ExecuteSqlAsync(
                $"""UPDATE inventory.stock_adjustments SET "Status" = 'Posting' WHERE "Id" = {id} AND "Status" = 'Draft'""", ct),
            _ => throw new ArgumentOutOfRangeException(nameof(table)),
        } == 1;

    private async Task<Dictionary<Guid, Item>> ItemsAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        return await db.Set<Item>().Include(i => i.Units).Where(i => list.Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
    }

    private Task<StockTransfer?> LoadTransferAsync(Guid id, CancellationToken ct) =>
        db.Set<StockTransfer>().Include(t => t.Lines)
            .Where(t => context.AllBranches || context.AllowedBranchIds.Contains(t.FromBranchId) || context.AllowedBranchIds.Contains(t.ToBranchId))
            .FirstOrDefaultAsync(t => t.Id == id, ct);

    private Task<StockAdjustment?> LoadAdjustmentAsync(Guid id, CancellationToken ct) =>
        db.Set<StockAdjustment>().Include(a => a.Lines).Where(a => context.AllBranches || context.AllowedBranchIds.Contains(a.BranchId))
            .FirstOrDefaultAsync(a => a.Id == id, ct);

    private async Task<TransferResponse> ToResponseAsync(StockTransfer t, IReadOnlyList<Guid> negative, CancellationToken ct)
    {
        var names = await db.Set<Branch>().Where(b => b.Id == t.FromBranchId || b.Id == t.ToBranchId).ToDictionaryAsync(b => b.Id, b => b.Name, ct);
        var ordered = t.Lines.OrderBy(l => l.LineNo).ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters().Where(i => i.TenantId == context.TenantId).Where(i => ordered.Select(l => l.ItemId).Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var available = await ledger.QuantitiesAsync(ordered.Select(l => (t.FromBranchId, l.ItemId)), ct);
        return new TransferResponse(t.Id, t.Number, t.Status, t.FromBranchId, names.GetValueOrDefault(t.FromBranchId) ?? "?", t.ToBranchId,
            names.GetValueOrDefault(t.ToBranchId) ?? "?", t.Date, t.Notes,
            ordered.Select(l => new StockDocLineResponse(l.ItemId, items.GetValueOrDefault(l.ItemId)?.Code ?? "?", items.GetValueOrDefault(l.ItemId)?.Name ?? "?",
                l.Unit, l.Factor, l.Quantity, t.Status == DocumentStatus.Posted ? l.UnitCost : null, l.Value,
                available.GetValueOrDefault((t.FromBranchId, l.ItemId)))).ToList(),
            t.TotalValue, t.PostedAt, negative);
    }

    private async Task<AdjustmentResponse> ToResponseAsync(StockAdjustment a, IReadOnlyList<Guid> negative, CancellationToken ct)
    {
        var branch = await db.Set<Branch>().Where(b => b.Id == a.BranchId).Select(b => b.Name).FirstOrDefaultAsync(ct) ?? "?";
        var ordered = a.Lines.OrderBy(l => l.LineNo).ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters().Where(i => i.TenantId == context.TenantId).Where(i => ordered.Select(l => l.ItemId).Contains(i.Id)).ToDictionaryAsync(i => i.Id, ct);
        var available = await ledger.QuantitiesAsync(ordered.Select(l => (a.BranchId, l.ItemId)), ct);
        return new AdjustmentResponse(a.Id, a.Number, a.Status, a.BranchId, branch, a.Date, a.Reason, a.Notes,
            ordered.Select(l => new StockDocLineResponse(l.ItemId, items.GetValueOrDefault(l.ItemId)?.Code ?? "?", items.GetValueOrDefault(l.ItemId)?.Name ?? "?",
                items.GetValueOrDefault(l.ItemId)?.BaseUnit ?? "PCS", 1m, l.QuantityChange, l.UnitCost, l.Value,
                available.GetValueOrDefault((a.BranchId, l.ItemId)))).ToList(),
            a.TotalValue, a.PostedAt, negative);
    }
}
