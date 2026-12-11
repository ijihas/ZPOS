// The stock posting engine (spec 5.12). Every document posts its movements through ApplyAsync inside the caller's
// transaction: the branch/item snapshot rows are created if missing, then locked (SELECT … FOR UPDATE, in a fixed
// order so concurrent postings cannot deadlock), the weighted average is applied and a ledger row is appended per
// movement. Service and non-stock items are skipped. Negative stock is allowed and flagged.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

/// <param name="Quantity">Signed base-unit quantity: positive in, negative out.</param>
/// <param name="UnitCost">Cost per base unit for an incoming movement; null takes the current average (or the item's purchase price when there is none).</param>
public sealed record StockMove(
    Guid BranchId, Guid ItemId, StockTransactionType Type, decimal Quantity, decimal? UnitCost,
    string ReferenceType, Guid ReferenceId, string? ReferenceNumber, DateTime Date, string? Note = null);

/// <param name="UnitCost">The cost the movement used: its incoming cost, or the average an outgoing line left at.</param>
public sealed record StockMoveResult(StockMove Move, decimal UnitCost, decimal Value, decimal BalanceQuantity, bool WentNegative);

public sealed class StockLedger(AppDbContext db, ITenantContext context)
{
    public async Task<IReadOnlyList<StockMoveResult>> ApplyAsync(IReadOnlyList<StockMove> moves, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Stock must be posted inside a transaction.");

        var itemIds = moves.Select(m => m.ItemId).Distinct().ToList();
        var items = await db.Set<Item>().IgnoreQueryFilters()
            .Where(i => i.TenantId == context.TenantId && itemIds.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id, ct);
        var stocked = moves.Where(m => items.TryGetValue(m.ItemId, out var item) && item.IsStocked && m.Quantity != 0).ToList();
        var results = new List<StockMoveResult>(moves.Count);
        var snapshots = await LockSnapshotsAsync(stocked.Select(m => (m.BranchId, m.ItemId)).Distinct().ToList(), ct);

        foreach (var move in moves)
        {
            if (!snapshots.TryGetValue((move.BranchId, move.ItemId), out var stock) || move.Quantity == 0)
            {
                // Services and non-stock items move no stock; they still report a cost (their purchase price) for callers.
                var cost = move.UnitCost ?? (items.TryGetValue(move.ItemId, out var i) ? i.PurchasePrice : 0m);
                results.Add(new StockMoveResult(move, cost, StockMath.RoundMoney(move.Quantity * cost), 0m, false));
                continue;
            }

            var before = new StockMath.Position(stock.Quantity, stock.AverageCost);
            StockMath.Position after;
            decimal unitCost;
            if (move.Quantity > 0)
            {
                unitCost = StockMath.RoundCost(move.UnitCost ?? (before.AverageCost > 0 ? before.AverageCost : items[move.ItemId].PurchasePrice));
                after = StockMath.In(before, move.Quantity, unitCost);
            }
            else
            {
                (after, unitCost) = StockMath.Out(before, -move.Quantity);
                // Nothing in stock ever had a cost: fall back to the item's purchase price.
                if (unitCost == 0) unitCost = items[move.ItemId].PurchasePrice;
            }

            var value = StockMath.RoundMoney(move.Quantity * unitCost);
            var wentNegative = after.Quantity < 0;
            stock.Quantity = after.Quantity;
            stock.AverageCost = after.AverageCost;
            stock.Value = after.Value;
            stock.LastMovementAt = move.Date;

            db.Add(new StockTransaction
            {
                BranchId = move.BranchId,
                ItemId = move.ItemId,
                Type = move.Type,
                Date = move.Date,
                Quantity = move.Quantity,
                UnitCost = unitCost,
                Value = value,
                BalanceQuantity = after.Quantity,
                BalanceAverageCost = after.AverageCost,
                WentNegative = wentNegative,
                ReferenceType = move.ReferenceType,
                ReferenceId = move.ReferenceId,
                ReferenceNumber = move.ReferenceNumber,
                Note = move.Note,
            });
            results.Add(new StockMoveResult(move, unitCost, value, after.Quantity, wentNegative));
        }
        return results;
    }

    /// <summary>
    /// Current stock without locking, for warnings before posting: (branch, item) → quantity.
    /// </summary>
    public async Task<Dictionary<(Guid BranchId, Guid ItemId), decimal>> QuantitiesAsync(IEnumerable<(Guid BranchId, Guid ItemId)> keys, CancellationToken ct)
    {
        var list = keys.Distinct().ToList();
        var itemIds = list.Select(k => k.ItemId).Distinct().ToList();
        var rows = await db.Set<ItemStock>().Where(s => itemIds.Contains(s.ItemId)).Select(s => new { s.BranchId, s.ItemId, s.Quantity }).ToListAsync(ct);
        return rows.Where(r => list.Contains((r.BranchId, r.ItemId))).ToDictionary(r => (r.BranchId, r.ItemId), r => r.Quantity);
    }

    private async Task<Dictionary<(Guid, Guid), ItemStock>> LockSnapshotsAsync(List<(Guid BranchId, Guid ItemId)> keys, CancellationToken ct)
    {
        if (keys.Count == 0) return [];
        var tenantId = context.TenantId;
        var now = DateTime.UtcNow;
        foreach (var (branchId, itemId) in keys)
        {
            var id = Guid.CreateVersion7();
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO inventory.item_stocks ("Id", "TenantId", "BranchId", "ItemId", "Quantity", "AverageCost", "Value", "CreatedAt", "IsDeleted")
                VALUES ({id}, {tenantId}, {branchId}, {itemId}, 0, 0, 0, {now}, FALSE)
                ON CONFLICT ("TenantId", "BranchId", "ItemId") DO NOTHING
                """, ct);
        }

        var branchIds = keys.Select(k => k.BranchId).Distinct().ToArray();
        var itemIds = keys.Select(k => k.ItemId).Distinct().ToArray();
        // Lock in a fixed order (id) so two postings touching the same rows wait instead of deadlocking.
        var rows = await db.Set<ItemStock>()
            .FromSql($"""
                SELECT * FROM inventory.item_stocks
                WHERE "TenantId" = {tenantId} AND "BranchId" = ANY({branchIds}) AND "ItemId" = ANY({itemIds})
                ORDER BY "Id"
                FOR UPDATE
                """)
            .IgnoreQueryFilters()
            .ToListAsync(ct);
        return rows.Where(r => keys.Contains((r.BranchId, r.ItemId))).ToDictionary(r => (r.BranchId, r.ItemId));
    }
}
