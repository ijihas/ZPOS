// Item master (spec 5.12; Figma "Product Master"): list with filters and the stock KPIs, create/edit with barcodes and
// alternate units, opening stock on create, a fast search for document lines and barcode lookup, and the item image.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Numbering;
using PosSaas.SharedKernel.Storage;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record ItemBarcodeDto(string Barcode, string? Unit);

public sealed record ItemUnitDto(string Unit, decimal Factor, decimal? SellingPrice);

public sealed record ItemBranchStock(Guid BranchId, string BranchName, decimal Quantity, decimal AverageCost, decimal Value);

public sealed record ItemResponse(
    Guid Id, string Code, string Name, string? NameAr, ItemType Type, Guid? CategoryId, string? CategoryName, Guid? BrandId, string? BrandName,
    string BaseUnit, decimal PurchasePrice, decimal SellingPrice, decimal? TaxRate, string? HsnSac, decimal ReorderLevel, string? ImageUrl,
    string? Location, string? Description, bool IsActive, IReadOnlyList<ItemBarcodeDto> Barcodes, IReadOnlyList<ItemUnitDto> Units,
    IReadOnlyList<ItemBranchStock> Stock, decimal TotalQuantity);

public enum StockState
{
    InStock,
    Low,
    Out,
    NotTracked,
}

public sealed record ItemListItem(
    Guid Id, string Code, string Name, string? NameAr, ItemType Type, string? CategoryName, string? Barcode, string BaseUnit,
    decimal SellingPrice, decimal PurchasePrice, decimal Quantity, decimal ReorderLevel, string? ImageUrl, bool IsActive, StockState StockState);

public sealed record ItemSummary(int TotalItems, int LowStock, int OutOfStock, decimal InventoryValue);

public sealed record ItemPage(IReadOnlyList<ItemListItem> Items, int Total, int Page, int PageSize, ItemSummary Summary);

public sealed record ItemQuery(
    string? Search = null, Guid? CategoryId = null, Guid? BrandId = null, ItemType? Type = null, bool? Active = null,
    StockState? Stock = null, Guid? BranchId = null, int Page = 1, int PageSize = 25);

public sealed record OpeningStockDto(decimal Quantity, decimal UnitCost);

public sealed record SaveItemRequest(
    string Name, string? Code = null, string? NameAr = null, ItemType Type = ItemType.Stock, Guid? CategoryId = null, Guid? BrandId = null,
    string? BaseUnit = null, decimal PurchasePrice = 0, decimal SellingPrice = 0, decimal? TaxRate = null, string? HsnSac = null,
    decimal ReorderLevel = 0, string? Location = null, string? Description = null, bool IsActive = true,
    IReadOnlyList<ItemBarcodeDto>? Barcodes = null, IReadOnlyList<ItemUnitDto>? Units = null,
    // Create only: stock already on hand at the current branch.
    OpeningStockDto? OpeningStock = null);

/// <summary>One product row of a CSV import: category and brand by name (a missing brand is created).</summary>
public sealed record ImportItemRow(
    string Name, string? Code = null, string? Barcode = null, string? CategoryName = null, string? BrandName = null, string? Unit = null,
    decimal SellingPrice = 0, decimal PurchasePrice = 0, decimal? TaxRate = null, decimal ReorderLevel = 0, decimal OpeningStock = 0,
    string? Location = null, string? Description = null, string? NameAr = null, bool IsActive = true);

public sealed record ImportItemsRequest(IReadOnlyList<ImportItemRow> Rows);

public sealed record ImportItemError(int Row, string Field, string Message);

public sealed record ImportItemsResult(int Created, IReadOnlyList<ImportItemError> Errors);

/// <summary>A line candidate for purchase, return, transfer and adjustment screens.</summary>
public sealed record ItemPick(
    Guid Id, string Code, string Name, string? NameAr, ItemType Type, string BaseUnit, string? Barcode, decimal PurchasePrice,
    decimal SellingPrice, decimal? TaxRate, decimal Available, decimal AverageCost, IReadOnlyList<ItemUnitDto> Units,
    // Set by a barcode lookup: the unit that barcode belongs to.
    string? MatchedUnit = null);

public sealed class ItemService(
    AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers, IFileStorage files, StockLedger ledger)
{
    public const string CodeDocumentType = "inventory.item";
    public const int MaxImageBytes = 2 * 1024 * 1024;
    public const int MaxBarcodes = 10;
    public const int MaxUnits = 5;

    public static readonly Error NotFound = Error.NotFound("item.not_found", "Item not found.");
    public static readonly Error CodeTaken = Error.Conflict("item.code_taken", "Another item already uses this code.");

    public static Error BarcodeTaken(string barcode) =>
        Error.Conflict("item.barcode_taken", "Another item already uses this barcode.", new Dictionary<string, object?> { ["barcode"] = barcode });

    public async Task<ItemPage> ListAsync(ItemQuery q, CancellationToken ct)
    {
        var page = Math.Max(1, q.Page);
        var pageSize = Math.Clamp(q.PageSize, 1, 100);
        var branchId = q.BranchId;

        var items = db.Set<Item>().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim();
            var pattern = $"%{EscapeLike(term)}%";
            items = items.Where(i => EF.Functions.ILike(i.Name, pattern, "\\") || EF.Functions.ILike(i.Code, pattern, "\\")
                || (i.NameAr != null && EF.Functions.ILike(i.NameAr, pattern, "\\")) || i.Barcodes.Any(b => b.Barcode == term));
        }
        if (q.CategoryId is { } category) items = items.Where(i => i.CategoryId == category);
        if (q.BrandId is { } brand) items = items.Where(i => i.BrandId == brand);
        if (q.Type is { } type) items = items.Where(i => i.Type == type);
        if (q.Active is { } active) items = items.Where(i => i.IsActive == active);

        var stock = db.Set<ItemStock>().Where(s => branchId == null || s.BranchId == branchId);
        var rows = items.Select(i => new
        {
            Item = i,
            Quantity = stock.Where(s => s.ItemId == i.Id).Sum(s => (decimal?)s.Quantity) ?? 0m,
            Value = stock.Where(s => s.ItemId == i.Id).Sum(s => (decimal?)s.Value) ?? 0m,
        });

        // KPIs over the filtered active items, before the stock filter (Figma: total, low, out of stock, value).
        var activeRows = rows.Where(r => r.Item.IsActive);
        var summary = new ItemSummary(
            await activeRows.CountAsync(ct),
            await activeRows.CountAsync(r => r.Item.Type == ItemType.Stock && r.Quantity > 0 && r.Quantity <= r.Item.ReorderLevel, ct),
            await activeRows.CountAsync(r => r.Item.Type == ItemType.Stock && r.Quantity <= 0, ct),
            await activeRows.SumAsync(r => r.Value, ct));

        rows = q.Stock switch
        {
            StockState.Low => rows.Where(r => r.Item.Type == ItemType.Stock && r.Quantity > 0 && r.Quantity <= r.Item.ReorderLevel),
            StockState.Out => rows.Where(r => r.Item.Type == ItemType.Stock && r.Quantity <= 0),
            StockState.InStock => rows.Where(r => r.Item.Type == ItemType.Stock && r.Quantity > r.Item.ReorderLevel),
            StockState.NotTracked => rows.Where(r => r.Item.Type != ItemType.Stock),
            _ => rows,
        };

        var total = await rows.CountAsync(ct);
        var pageRows = await rows.OrderBy(r => r.Item.Name).ThenBy(r => r.Item.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var ids = pageRows.Select(r => r.Item.Id).ToList();
        var categoryIds = pageRows.Select(r => r.Item.CategoryId).OfType<Guid>().Distinct().ToList();
        var categories = await db.Set<Category>().Where(c => categoryIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var barcodes = (await db.Set<ItemBarcode>().Where(b => ids.Contains(b.ItemId)).OrderBy(b => b.CreatedAt).ToListAsync(ct))
            .GroupBy(b => b.ItemId).ToDictionary(g => g.Key, g => g.First().Barcode);

        return new ItemPage(
            pageRows.Select(r => new ItemListItem(r.Item.Id, r.Item.Code, r.Item.Name, r.Item.NameAr, r.Item.Type,
                r.Item.CategoryId is { } cat ? categories.GetValueOrDefault(cat) : null, barcodes.GetValueOrDefault(r.Item.Id), r.Item.BaseUnit,
                r.Item.SellingPrice, r.Item.PurchasePrice, r.Quantity, r.Item.ReorderLevel, r.Item.ImageUrl, r.Item.IsActive,
                StateOf(r.Item, r.Quantity))).ToList(),
            total, page, pageSize, summary);
    }

    public async Task<Result<ItemResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await Load().FirstOrDefaultAsync(i => i.Id == id, ct) is { } item ? await ToResponseAsync(item, ct) : NotFound;

    /// <summary>Active items matching a name, code or exact barcode, with what is available at the branch (document lines).</summary>
    public async Task<List<ItemPick>> SearchAsync(string? term, Guid? branchId, bool stockOnly, CancellationToken ct)
    {
        var query = Load().Where(i => i.IsActive);
        if (stockOnly) query = query.Where(i => i.Type == ItemType.Stock);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            var pattern = $"%{EscapeLike(t)}%";
            query = query.Where(i => EF.Functions.ILike(i.Name, pattern, "\\") || EF.Functions.ILike(i.Code, pattern, "\\")
                || (i.NameAr != null && EF.Functions.ILike(i.NameAr, pattern, "\\")) || i.Barcodes.Any(b => b.Barcode == t));
        }
        var items = await query.OrderBy(i => i.Name).Take(20).ToListAsync(ct);
        return await ToPicksAsync(items, branchId, null, ct);
    }

    /// <summary>The item a scanned barcode belongs to, with the unit of that barcode (e.g. a carton).</summary>
    public async Task<Result<ItemPick>> LookupBarcodeAsync(string barcode, Guid? branchId, CancellationToken ct)
    {
        var code = barcode.Trim();
        var match = await db.Set<ItemBarcode>().Where(b => b.Barcode == code).Select(b => new { b.ItemId, b.Unit }).FirstOrDefaultAsync(ct);
        var item = match is null
            ? await Load().FirstOrDefaultAsync(i => i.Code == code, ct)
            : await Load().FirstOrDefaultAsync(i => i.Id == match.ItemId, ct);
        if (item is null) return NotFound;
        return (await ToPicksAsync([item], branchId, match?.Unit, ct))[0];
    }

    public async Task<Result<ItemResponse>> CreateAsync(SaveItemRequest request, CancellationToken ct)
    {
        if (await ValidateAsync(request, null, ct) is { } invalid) return invalid;
        if (request.OpeningStock is { } opening && (opening.Quantity < 0 || opening.UnitCost < 0))
            return new ValidationErrors().Add("openingStock", "validation.invalid_value").ToError()!;

        var code = Blank(request.Code)?.ToUpperInvariant() ?? await numbers.NextAsync(await HeadOfficeAsync(ct), CodeDocumentType, DateTime.UtcNow, ct);
        if (await db.Set<Item>().AnyAsync(i => i.Code == code, ct)) return CodeTaken;

        var item = new Item { Code = code };
        Apply(item, request);
        db.Add(item);
        audit.Record(AuditActions.ItemCreated, nameof(Item), item.Id, new { item.Code, item.Name });

        // Opening stock at the user's branch (or the head office), straight into the ledger.
        if (request.OpeningStock is { Quantity: > 0 } stock && item.IsStocked)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.SaveChangesAsync(ct);
            var branchId = context.BranchId ?? await HeadOfficeAsync(ct);
            await ledger.ApplyAsync([new StockMove(branchId, item.Id, StockTransactionType.Opening, StockMath.RoundQuantity(stock.Quantity),
                StockMath.RoundCost(stock.UnitCost), "opening", item.Id, item.Code, DateTime.UtcNow)], ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        else
        {
            await db.SaveChangesAsync(ct);
        }
        return await ToResponseAsync(item, ct);
    }

    public async Task<Result<ItemResponse>> UpdateAsync(Guid id, SaveItemRequest request, CancellationToken ct)
    {
        if (await Load().FirstOrDefaultAsync(i => i.Id == id, ct) is not { } item) return NotFound;
        if (await ValidateAsync(request, item, ct) is { } invalid) return invalid;
        var code = Blank(request.Code)?.ToUpperInvariant() ?? item.Code;
        if (code != item.Code && await db.Set<Item>().AnyAsync(i => i.Code == code && i.Id != id, ct)) return CodeTaken;

        var before = new { item.Code, item.Name, item.SellingPrice, item.PurchasePrice, item.TaxRate };
        item.Code = code;
        Apply(item, request);
        audit.Record(AuditActions.ItemUpdated, nameof(Item), item.Id,
            new { before, after = new { item.Code, item.Name, item.SellingPrice, item.PurchasePrice, item.TaxRate } });
        await db.SaveChangesAsync(ct);
        return await ToResponseAsync(item, ct);
    }

    public const int MaxImportRows = 2000;

    /// <summary>Creates the rows one by one (opening stock at cost = purchase price); a row that fails is reported and skipped.</summary>
    public async Task<Result<ImportItemsResult>> ImportAsync(ImportItemsRequest request, Func<string, string> describe, CancellationToken ct)
    {
        var rows = request.Rows ?? [];
        if (rows.Count == 0 || rows.Count > MaxImportRows)
            return new ValidationErrors().Add("rows", rows.Count == 0 ? "validation.required" : "validation.too_many").ToError()!;

        var categories = await db.Set<Category>().Select(c => new { c.Id, c.Name }).ToListAsync(ct);
        var created = 0;
        var errors = new List<ImportItemError>();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            Guid? categoryId = null;
            if (Blank(row.CategoryName) is { } categoryName)
            {
                categoryId = categories.FirstOrDefault(c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase))?.Id;
                if (categoryId is null) { errors.Add(new ImportItemError(i + 1, "categoryName", describe("validation.unknown_category"))); continue; }
            }
            Guid? brandId = null;
            if (Blank(row.BrandName) is { } brandName)
            {
                var brand = await db.Set<Brand>().FirstOrDefaultAsync(b => b.Name.ToLower() == brandName.ToLower(), ct);
                if (brand is null && brandName.Length <= 100)
                {
                    brand = new Brand { Name = brandName };
                    db.Add(brand);
                    await db.SaveChangesAsync(ct);
                }
                brandId = brand?.Id;
            }

            var unit = Blank(row.Unit)?.ToUpperInvariant();
            var result = await CreateAsync(new SaveItemRequest(
                row.Name, Blank(row.Code), Blank(row.NameAr), ItemType.Stock, categoryId, brandId, unit, row.PurchasePrice, row.SellingPrice, row.TaxRate,
                null, row.ReorderLevel, Blank(row.Location), Blank(row.Description), row.IsActive,
                Blank(row.Barcode) is { } barcode ? [new ItemBarcodeDto(barcode, null)] : null, null,
                row.OpeningStock > 0 ? new OpeningStockDto(row.OpeningStock, row.PurchasePrice) : null), ct);
            if (result.IsSuccess) { created++; continue; }
            db.ChangeTracker.Clear();
            var error = result.Error!;
            if (error.Fields is { Count: > 0 } fields)
                errors.AddRange(fields.Select(f => new ImportItemError(i + 1, f.Key, describe(f.Value.FirstOrDefault() ?? error.Code))));
            else errors.Add(new ImportItemError(i + 1, "", describe(error.Code)));
        }
        return new ImportItemsResult(created, errors);
    }

    /// <summary>Soft delete, only when the item never moved stock (otherwise mark it inactive).</summary>
    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await Load().FirstOrDefaultAsync(i => i.Id == id, ct) is not { } item) return NotFound;
        if (await db.Set<StockTransaction>().AnyAsync(t => t.ItemId == id, ct) || await UsedOnDocumentsAsync(id, ct))
            return Error.Conflict("item.in_use", "This item has stock movements or documents. Mark it inactive instead.");

        db.Remove(item);
        foreach (var barcode in item.Barcodes.ToList()) db.Remove(barcode);
        foreach (var unit in item.Units.ToList()) db.Remove(unit);
        audit.Record(AuditActions.ItemDeleted, nameof(Item), item.Id, new { item.Code, item.Name });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result<ItemResponse>> SetImageAsync(Guid id, Stream content, long length, CancellationToken ct)
    {
        if (await Load().FirstOrDefaultAsync(i => i.Id == id, ct) is not { } item) return NotFound;
        var invalid = Error.Validation(new Dictionary<string, string[]> { ["file"] = ["validation.image_format"] });
        if (length > MaxImageBytes) return Error.Validation(new Dictionary<string, string[]> { ["file"] = ["validation.image_too_large"] });

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxImageBytes) return Error.Validation(new Dictionary<string, string[]> { ["file"] = ["validation.image_too_large"] });
        if (LogoFiles.ExtensionOf(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)) is not { } extension) return invalid;

        var name = $"{Guid.CreateVersion7():N}.{extension}";
        buffer.Position = 0;
        await files.SaveAsync(ItemImages.StoragePath(context.TenantId, name), buffer, ct);
        var old = ItemImages.NameFromUrl(context.TenantId, item.ImageUrl);
        item.ImageUrl = ItemImages.Url(context.TenantId, name);
        await db.SaveChangesAsync(ct);
        if (old is not null) await files.DeleteAsync(ItemImages.StoragePath(context.TenantId, old), ct);
        return await ToResponseAsync(item, ct);
    }

    public async Task<Result<ItemResponse>> RemoveImageAsync(Guid id, CancellationToken ct)
    {
        if (await Load().FirstOrDefaultAsync(i => i.Id == id, ct) is not { } item) return NotFound;
        var old = ItemImages.NameFromUrl(context.TenantId, item.ImageUrl);
        item.ImageUrl = null;
        await db.SaveChangesAsync(ct);
        if (old is not null) await files.DeleteAsync(ItemImages.StoragePath(context.TenantId, old), ct);
        return await ToResponseAsync(item, ct);
    }

    // ---- helpers ----------------------------------------------------------------------------------------------------

    internal IQueryable<Item> Load() => db.Set<Item>().Include(i => i.Barcodes).Include(i => i.Units);

    internal async Task<List<ItemPick>> ToPicksAsync(List<Item> items, Guid? branchId, string? matchedUnit, CancellationToken ct)
    {
        var ids = items.Select(i => i.Id).ToList();
        var stock = await db.Set<ItemStock>().Where(s => ids.Contains(s.ItemId) && (branchId == null || s.BranchId == branchId))
            .GroupBy(s => s.ItemId)
            .Select(g => new { ItemId = g.Key, Quantity = g.Sum(s => s.Quantity), Value = g.Sum(s => s.Value) })
            .ToDictionaryAsync(x => x.ItemId, ct);
        return items.Select(i =>
        {
            var s = stock.GetValueOrDefault(i.Id);
            var quantity = s?.Quantity ?? 0m;
            var average = quantity > 0 ? StockMath.RoundCost(s!.Value / quantity) : i.PurchasePrice;
            return new ItemPick(i.Id, i.Code, i.Name, i.NameAr, i.Type, i.BaseUnit, i.Barcodes.OrderBy(b => b.CreatedAt).Select(b => b.Barcode).FirstOrDefault(),
                i.PurchasePrice, i.SellingPrice, i.TaxRate, quantity, average,
                i.Units.OrderBy(u => u.Factor).Select(u => new ItemUnitDto(u.Unit, u.Factor, u.SellingPrice)).ToList(), matchedUnit);
        }).ToList();
    }

    private async Task<ItemResponse> ToResponseAsync(Item item, CancellationToken ct)
    {
        var category = item.CategoryId is { } c ? await db.Set<Category>().Where(x => x.Id == c).Select(x => x.Name).FirstOrDefaultAsync(ct) : null;
        var brand = item.BrandId is { } b ? await db.Set<Brand>().Where(x => x.Id == b).Select(x => x.Name).FirstOrDefaultAsync(ct) : null;
        var stock = await (from s in db.Set<ItemStock>()
                           join br in db.Set<Branch>() on s.BranchId equals br.Id
                           where s.ItemId == item.Id
                           orderby br.IsHeadOffice descending, br.Code
                           select new ItemBranchStock(s.BranchId, br.Name, s.Quantity, s.AverageCost, s.Value)).ToListAsync(ct);
        return new ItemResponse(item.Id, item.Code, item.Name, item.NameAr, item.Type, item.CategoryId, category, item.BrandId, brand, item.BaseUnit,
            item.PurchasePrice, item.SellingPrice, item.TaxRate, item.HsnSac, item.ReorderLevel, item.ImageUrl, item.Location, item.Description,
            item.IsActive,
            item.Barcodes.Where(x => !x.IsDeleted).OrderBy(x => x.CreatedAt).Select(x => new ItemBarcodeDto(x.Barcode, x.Unit)).ToList(),
            item.Units.Where(x => !x.IsDeleted).OrderBy(x => x.Factor).Select(x => new ItemUnitDto(x.Unit, x.Factor, x.SellingPrice)).ToList(),
            stock, stock.Sum(s => s.Quantity));
    }

    private void Apply(Item item, SaveItemRequest r)
    {
        item.Name = r.Name.Trim();
        item.NameAr = Blank(r.NameAr);
        item.Type = r.Type;
        item.CategoryId = r.CategoryId;
        item.BrandId = r.BrandId;
        item.BaseUnit = Blank(r.BaseUnit)?.ToUpperInvariant() ?? UnitCodes.Piece;
        item.PurchasePrice = StockMath.RoundCost(r.PurchasePrice);
        item.SellingPrice = StockMath.RoundMoney(r.SellingPrice);
        item.TaxRate = r.TaxRate;
        item.HsnSac = Blank(r.HsnSac);
        item.ReorderLevel = StockMath.RoundQuantity(r.ReorderLevel);
        item.Location = Blank(r.Location);
        item.Description = Blank(r.Description);
        item.IsActive = r.IsActive;

        var barcodes = NormalizeBarcodes(r.Barcodes);
        foreach (var gone in item.Barcodes.Where(b => barcodes.All(w => w.Barcode != b.Barcode)).ToList())
        {
            item.Barcodes.Remove(gone);
            db.Remove(gone);
        }
        foreach (var wanted in barcodes)
        {
            var existing = item.Barcodes.FirstOrDefault(b => b.Barcode == wanted.Barcode);
            if (existing is null) item.Barcodes.Add(new ItemBarcode { ItemId = item.Id, Barcode = wanted.Barcode, Unit = wanted.Unit });
            else existing.Unit = wanted.Unit;
        }

        var units = (r.Units ?? []).Select(u => u with { Unit = u.Unit.Trim().ToUpperInvariant() }).ToList();
        foreach (var gone in item.Units.Where(u => units.All(w => w.Unit != u.Unit)).ToList())
        {
            item.Units.Remove(gone);
            db.Remove(gone);
        }
        foreach (var wanted in units)
        {
            var existing = item.Units.FirstOrDefault(u => u.Unit == wanted.Unit);
            if (existing is null) item.Units.Add(new ItemUnit { ItemId = item.Id, Unit = wanted.Unit, Factor = wanted.Factor, SellingPrice = wanted.SellingPrice });
            else
            {
                existing.Factor = wanted.Factor;
                existing.SellingPrice = wanted.SellingPrice;
            }
        }
    }

    private async Task<Error?> ValidateAsync(SaveItemRequest r, Item? existing, CancellationToken ct)
    {
        var company = await db.Set<Company>().FirstAsync(c => c.Id == context.TenantId, ct);
        var allowedRates = CompanySettingsService.AllowedRates(CompanyDefaults.RegisteredTaxMode(company.Country), company.Country);
        var baseUnit = Blank(r.BaseUnit)?.ToUpperInvariant() ?? UnitCodes.Piece;
        var units = r.Units ?? [];
        var barcodes = NormalizeBarcodes(r.Barcodes);

        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(r.Name), "name", "validation.required")
            .AddIf(r.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(r.NameAr?.Trim().Length > 200, "nameAr", "validation.too_long")
            .AddIf(Blank(r.Code) is { } code && (code.Length > 40 || code.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('-' or '_' or '.'))),
                "code", "validation.invalid_value")
            .AddIf(!Enum.IsDefined(r.Type), "type", "validation.invalid_value")
            .AddIf(!UnitCodes.IsKnown(baseUnit), "baseUnit", "validation.invalid_value")
            .AddIf(r.PurchasePrice < 0, "purchasePrice", "validation.must_not_be_negative")
            .AddIf(r.SellingPrice < 0, "sellingPrice", "validation.must_not_be_negative")
            .AddIf(r.TaxRate is { } rate && company.TaxMode != TaxMode.None && !allowedRates.Contains(rate), "taxRate", "validation.tax_rate")
            .AddIf(r.HsnSac is { } hsn && !string.IsNullOrWhiteSpace(hsn) && (hsn.Trim().Length is < 2 or > 16 || !hsn.Trim().All(char.IsAsciiDigit)),
                "hsnSac", "validation.invalid_value")
            .AddIf(r.ReorderLevel < 0, "reorderLevel", "validation.must_not_be_negative")
            .AddIf(r.Location?.Trim().Length > 64, "location", "validation.too_long")
            .AddIf(r.Description?.Length > 2000, "description", "validation.too_long")
            .AddIf(barcodes.Count > MaxBarcodes, "barcodes", "validation.too_many")
            .AddIf(barcodes.Any(b => b.Barcode.Length > 64 || b.Barcode.Any(char.IsWhiteSpace)), "barcodes", "validation.invalid_value")
            .AddIf(units.Count > MaxUnits, "units", "validation.too_many")
            .AddIf(units.Any(u => !UnitCodes.IsKnown(u.Unit?.Trim().ToUpperInvariant()) || u.Unit.Trim().ToUpperInvariant() == baseUnit),
                "units", "validation.invalid_value")
            .AddIf(units.Any(u => u.Factor <= 0 || u.Factor > 100_000), "units", "validation.must_be_positive")
            .AddIf(units.Select(u => u.Unit?.Trim().ToUpperInvariant()).Distinct().Count() != units.Count, "units", "validation.duplicate")
            .AddIf(barcodes.Any(b => b.Unit is { } u && u != baseUnit && units.All(x => x.Unit?.Trim().ToUpperInvariant() != u)), "barcodes", "validation.invalid_value");

        if (r.CategoryId is { } category && !await db.Set<Category>().AnyAsync(c => c.Id == category, ct)) errors.Add("categoryId", "validation.invalid_value");
        if (r.BrandId is { } brand && !await db.Set<Brand>().AnyAsync(b => b.Id == brand, ct)) errors.Add("brandId", "validation.invalid_value");
        // An item that already moved stock keeps its type and base unit (quantities in the ledger are in that unit).
        if (existing is not null && (existing.Type != r.Type || existing.BaseUnit != baseUnit)
            && await db.Set<StockTransaction>().AnyAsync(t => t.ItemId == existing.Id, ct))
            errors.Add(existing.Type != r.Type ? "type" : "baseUnit", "validation.locked_after_stock");
        if (errors.ToError() is { } invalid) return invalid;

        var codes = barcodes.Select(b => b.Barcode).ToList();
        var taken = await db.Set<ItemBarcode>().Where(b => codes.Contains(b.Barcode) && (existing == null || b.ItemId != existing.Id))
            .Select(b => b.Barcode).FirstOrDefaultAsync(ct);
        return taken is null ? null : BarcodeTaken(taken);
    }

    private static List<ItemBarcodeDto> NormalizeBarcodes(IReadOnlyList<ItemBarcodeDto>? barcodes) =>
        (barcodes ?? []).Where(b => !string.IsNullOrWhiteSpace(b.Barcode))
            .Select(b => new ItemBarcodeDto(b.Barcode.Trim(), Blank(b.Unit)?.ToUpperInvariant()))
            .GroupBy(b => b.Barcode).Select(g => g.First()).ToList();

    private async Task<bool> UsedOnDocumentsAsync(Guid itemId, CancellationToken ct) =>
        await db.Set<PurchaseInvoiceLine>().AnyAsync(l => l.ItemId == itemId, ct)
        || await db.Set<PurchaseOrderLine>().AnyAsync(l => l.ItemId == itemId, ct)
        || await db.Set<PurchaseReturnLine>().AnyAsync(l => l.ItemId == itemId, ct)
        || await db.Set<StockTransferLine>().AnyAsync(l => l.ItemId == itemId, ct)
        || await db.Set<StockAdjustmentLine>().AnyAsync(l => l.ItemId == itemId, ct);

    internal async Task<Guid> HeadOfficeAsync(CancellationToken ct) =>
        await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct);

    internal static StockState StateOf(Item item, decimal quantity) =>
        item.Type != ItemType.Stock ? StockState.NotTracked
        : quantity <= 0 ? StockState.Out
        : quantity <= item.ReorderLevel ? StockState.Low
        : StockState.InStock;

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}

/// <summary>Item images: stored at items/{company}/{name}, served publicly at /api/item-images/{company}/{name} (POS and receipts).</summary>
public static class ItemImages
{
    public static string StoragePath(Guid companyId, string name) => $"items/{companyId:N}/{name}";

    public static string Url(Guid companyId, string name) => $"/api/item-images/{companyId:N}/{name}";

    public static string? NameFromUrl(Guid companyId, string? url)
    {
        var prefix = Url(companyId, string.Empty);
        return url is not null && url.StartsWith(prefix, StringComparison.Ordinal) && LogoFiles.IsValidName(url[prefix.Length..]) ? url[prefix.Length..] : null;
    }
}
