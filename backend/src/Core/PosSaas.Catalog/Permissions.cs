// Permission keys owned by the "catalog" module (granted to roles, checked on endpoints).
namespace PosSaas.Catalog;

public static class CatalogPermissions
{
    public const string View = "catalog.product.view";
    public const string Manage = "catalog.product.manage";

    public static readonly IReadOnlyList<string> All = [View, Manage];
}
