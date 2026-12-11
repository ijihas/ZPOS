// A place where stock is kept inside a branch (store floor, warehouse, shelf...). A master for now: stock quantities
// are still kept per branch (D-046).
using PosSaas.SharedKernel;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Domain;

public enum StockLocationType
{
    Store,
    Warehouse,
    Shelf,
    Transit,
    Other,
}

public sealed class StockLocation : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public StockLocationType Type { get; set; } = StockLocationType.Store;
    public bool IsActive { get; set; } = true;
}
