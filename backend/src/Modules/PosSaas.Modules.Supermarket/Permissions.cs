// Permission keys owned by the "supermarket" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.Supermarket;

public static class SupermarketPermissions
{
    public const string Checkout = "supermarket.checkout";
    public const string StockAdjust = "supermarket.stock.adjust";

    public static readonly IReadOnlyList<string> All = [Checkout, StockAdjust];
}
