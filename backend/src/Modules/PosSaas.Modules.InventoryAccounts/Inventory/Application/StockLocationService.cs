// Stock locations (Master → Stock Location): code (LOC-001 when none is given), name, branch, type and status. A
// branch the user cannot access is neither listed nor accepted.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record StockLocationResponse(Guid Id, string Code, string Name, Guid BranchId, string BranchName, StockLocationType Type, bool IsActive);

public sealed record SaveStockLocationRequest(string Name, Guid BranchId, string? Code = null, StockLocationType Type = StockLocationType.Store, bool IsActive = true);

public sealed class StockLocationService(AppDbContext db, ITenantContext context)
{
    public static readonly Error NotFound = Error.NotFound("stock_location.not_found", "Stock location not found.");
    public static readonly Error CodeTaken = Error.Conflict("stock_location.code_taken", "Another stock location already uses this code.");
    public static readonly Error NameTaken = Error.Conflict("stock_location.name_taken", "This branch already has a location with this name.");

    public async Task<List<StockLocationResponse>> ListAsync(Guid? branchId, CancellationToken ct)
    {
        var query = from l in db.Set<StockLocation>()
                    join b in db.Set<Branch>() on l.BranchId equals b.Id
                    select new { l, BranchName = b.Name };
        if (branchId is { } only) query = query.Where(x => x.l.BranchId == only);
        var rows = await query.OrderBy(x => x.BranchName).ThenBy(x => x.l.Code).ToListAsync(ct);
        return rows.Where(x => context.CanAccessBranch(x.l.BranchId)).Select(x => ToResponse(x.l, x.BranchName)).ToList();
    }

    public async Task<Result<StockLocationResponse>> SaveAsync(Guid? id, SaveStockLocationRequest r, CancellationToken ct)
    {
        var name = r.Name?.Trim() ?? string.Empty;
        var code = string.IsNullOrWhiteSpace(r.Code) ? null : r.Code.Trim().ToUpperInvariant();
        var branch = await db.Set<Branch>().FirstOrDefaultAsync(b => b.Id == r.BranchId, ct);
        var errors = new ValidationErrors()
            .AddIf(name.Length == 0, "name", "validation.required")
            .AddIf(name.Length > 100, "name", "validation.too_long")
            .AddIf(code?.Length > 40, "code", "validation.too_long")
            .AddIf(branch is null || !context.CanAccessBranch(r.BranchId), "branchId", "validation.invalid_value")
            .AddIf(!Enum.IsDefined(r.Type), "type", "validation.invalid_value");
        if (errors.ToError() is { } invalid) return invalid;

        var location = id is null ? new StockLocation() : await db.Set<StockLocation>().FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location is null || (id is not null && !context.CanAccessBranch(location.BranchId))) return NotFound;

        code ??= location.Code is { Length: > 0 } existing ? existing : await NextCodeAsync(ct);
        if (await db.Set<StockLocation>().AnyAsync(l => l.Code == code && l.Id != location.Id, ct)) return CodeTaken;
        if (await db.Set<StockLocation>().AnyAsync(l => l.BranchId == r.BranchId && l.Name.ToLower() == name.ToLower() && l.Id != location.Id, ct))
            return NameTaken;

        if (id is null) db.Add(location);
        location.Code = code;
        location.Name = name;
        location.BranchId = r.BranchId;
        location.Type = r.Type;
        location.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        return ToResponse(location, branch!.Name);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        var location = await db.Set<StockLocation>().FirstOrDefaultAsync(l => l.Id == id, ct);
        if (location is null || !context.CanAccessBranch(location.BranchId)) return NotFound;
        db.Remove(location);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>LOC-001, LOC-002…: one more than the highest number in use (deleted codes included).</summary>
    private async Task<string> NextCodeAsync(CancellationToken ct)
    {
        var codes = await db.Set<StockLocation>().IgnoreQueryFilters().Where(l => l.TenantId == context.TenantId && l.Code.StartsWith("LOC-"))
            .Select(l => l.Code).ToListAsync(ct);
        var max = codes.Select(c => int.TryParse(c[4..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return $"LOC-{max + 1:D3}";
    }

    private static StockLocationResponse ToResponse(StockLocation l, string branchName) =>
        new(l.Id, l.Code, l.Name, l.BranchId, branchName, l.Type, l.IsActive);
}
