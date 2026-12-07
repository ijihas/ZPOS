// Permission keys owned by the "laundry" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.Laundry;

public static class LaundryPermissions
{
    public const string OrderCreate = "laundry.order.create";
    public const string OrderDeliver = "laundry.order.deliver";

    public static readonly IReadOnlyList<string> All = [OrderCreate, OrderDeliver];
}
