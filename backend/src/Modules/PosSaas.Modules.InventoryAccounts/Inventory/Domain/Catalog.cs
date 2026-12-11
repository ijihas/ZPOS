// Item master (spec 5.12): items with names in English and Arabic, codes, barcodes, category, brand, a base unit and
// alternate units with conversion factors, type, prices, tax, HSN/SAC and reorder level. Categories and brands are
// small per-company lists.
using PosSaas.SharedKernel;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Domain;

public enum ItemType
{
    /// <summary>Tracked in stock with a weighted average cost.</summary>
    Stock,

    /// <summary>A service (e.g. washing): never in stock.</summary>
    Service,

    /// <summary>A product that is bought or sold but not counted (e.g. carry bags).</summary>
    NonStock,
}

public sealed class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    /// <summary>Null for a top-level category.</summary>
    public Guid? ParentId { get; set; }
    /// <summary>Inactive categories stay on their items but are not offered for new ones.</summary>
    public bool IsActive { get; set; } = true;
}

public sealed class Brand : BaseEntity
{
    public string Name { get; set; } = string.Empty;
}

public sealed class Item : BaseEntity
{
    /// <summary>SKU / product code, unique per company; generated as PRD-000001 when not given.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public ItemType Type { get; set; } = ItemType.Stock;
    public Guid? CategoryId { get; set; }
    public Guid? BrandId { get; set; }

    /// <summary>The unit stock is counted in (see <see cref="UnitCodes"/>).</summary>
    public string BaseUnit { get; set; } = UnitCodes.Piece;

    /// <summary>Last or standard purchase price per base unit (4 decimals, spec 3.6).</summary>
    public decimal PurchasePrice { get; set; }

    /// <summary>Selling price per base unit (2 decimals), as entered: tax-inclusive or not per the company setting.</summary>
    public decimal SellingPrice { get; set; }

    /// <summary>Tax rate in percent; null uses the company's default rate.</summary>
    public decimal? TaxRate { get; set; }

    public string? HsnSac { get; set; }

    /// <summary>Base-unit quantity at or below which the item is "low stock".</summary>
    public decimal ReorderLevel { get; set; }

    public string? ImageUrl { get; set; }

    /// <summary>Shelf or aisle, e.g. "Aisle A-01".</summary>
    public string? Location { get; set; }

    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public List<ItemBarcode> Barcodes { get; set; } = [];
    public List<ItemUnit> Units { get; set; } = [];

    public bool IsStocked => Type == ItemType.Stock;
}

/// <summary>A barcode of an item, unique per company. A barcode can belong to an alternate unit (a carton's barcode).</summary>
public sealed class ItemBarcode : BaseEntity
{
    public Guid ItemId { get; set; }
    public string Barcode { get; set; } = string.Empty;

    /// <summary>The unit this barcode sells/buys in; null = the base unit.</summary>
    public string? Unit { get; set; }
}

/// <summary>An alternate unit: <see cref="Factor"/> base units make one of it (e.g. CTN = 24 PCS).</summary>
public sealed class ItemUnit : BaseEntity
{
    public Guid ItemId { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal Factor { get; set; }

    /// <summary>Optional selling price for this unit (otherwise base price × factor).</summary>
    public decimal? SellingPrice { get; set; }
}

/// <summary>The units offered for items: count, weight, volume, length and packs.</summary>
public static class UnitCodes
{
    public const string Piece = "PCS";

    public static readonly IReadOnlyList<string> All =
        ["PCS", "KG", "G", "L", "ML", "M", "CM", "BOX", "CTN", "PACK", "BAG", "BTL", "CAN", "DOZ", "PAIR", "SET", "ROLL", "SQM", "HR"];

    public static bool IsKnown(string? code) => code is not null && All.Contains(code);
}
