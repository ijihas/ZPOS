// Permission keys owned by the "retail-pos" module (granted to roles, checked on endpoints once it is built).
namespace PosSaas.Modules.RetailPos;

public static class RetailPosPermissions
{
    public const string Checkout = "retail-pos.checkout";
    public const string HoldBill = "retail-pos.bill.hold";

    public static readonly IReadOnlyList<string> All = [Checkout, HoldBill];
}
