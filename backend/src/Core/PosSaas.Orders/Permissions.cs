// Permission keys owned by the "orders" module, with the system roles that get them by default (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Orders;

public static class OrdersPermissions
{
    public const string Void = "orders.void";
    public const string Refund = "orders.refund";

    public static readonly PermissionDefinition[] Definitions =
    [
        new(Void, "orders", [SystemRole.Manager]),
        new(Refund, "orders", [SystemRole.Manager]),
    ];
}
