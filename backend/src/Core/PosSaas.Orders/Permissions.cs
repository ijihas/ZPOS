// Permission keys owned by the "orders" module (granted to roles, checked on endpoints).
namespace PosSaas.Orders;

public static class OrdersPermissions
{
    public const string Create = "orders.create";
    public const string Void = "orders.void";
    public const string Refund = "orders.refund";

    public static readonly IReadOnlyList<string> All = [Create, Void, Refund];
}
