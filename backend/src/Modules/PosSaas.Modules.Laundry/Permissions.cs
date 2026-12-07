// Permission keys owned by the "laundry" module, with the system roles that get them by default (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Modules.Laundry;

public static class LaundryPermissions
{
    public const string OrderView = "laundry.order.view";
    public const string OrderCreate = "laundry.order.create";
    public const string OrderUpdateStatus = "laundry.order.update_status";
    public const string OrderCancel = "laundry.order.cancel";
    public const string OrderDiscount = "laundry.order.discount";
    public const string PaymentCollect = "laundry.payment.collect";
    public const string PriceListManage = "laundry.pricelist.manage";
    public const string DeliveryManage = "laundry.delivery.manage";
    public const string ReportsView = "laundry.reports.view";

    /// <summary>Staff (laundry workers) update statuses but never touch prices or payments (spec 4.3).</summary>
    public static readonly PermissionDefinition[] Definitions =
    [
        new(OrderView, "laundry", [SystemRole.Manager, SystemRole.Cashier, SystemRole.Staff]),
        new(OrderCreate, "laundry", [SystemRole.Manager, SystemRole.Cashier]),
        new(OrderUpdateStatus, "laundry", [SystemRole.Manager, SystemRole.Cashier, SystemRole.Staff]),
        new(OrderCancel, "laundry", [SystemRole.Manager]),
        new(OrderDiscount, "laundry", [SystemRole.Manager]),
        new(PaymentCollect, "laundry", [SystemRole.Manager, SystemRole.Cashier]),
        new(PriceListManage, "laundry", [SystemRole.Manager]),
        new(DeliveryManage, "laundry", [SystemRole.Manager]),
        new(ReportsView, "laundry", [SystemRole.Manager]),
    ];
}
