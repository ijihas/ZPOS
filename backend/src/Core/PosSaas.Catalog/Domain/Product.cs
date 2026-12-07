// Placeholder entity: A sellable item or service in the tenant's catalog.
using PosSaas.SharedKernel;

namespace PosSaas.Catalog.Domain;

public sealed class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Sku { get; set; }
    public decimal Price { get; set; }
}
