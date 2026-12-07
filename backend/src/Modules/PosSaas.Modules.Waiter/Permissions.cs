// Permission keys owned by the "waiter" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.Waiter;

public static class WaiterPermissions
{
    public const string OrderCreate = "waiter.order.create";
    public const string OrderSend = "waiter.order.send";

    public static readonly IReadOnlyList<string> All = [OrderCreate, OrderSend];
}
