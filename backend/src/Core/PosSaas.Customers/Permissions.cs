// Permission keys owned by the "customers" module (granted to roles, checked on endpoints).
namespace PosSaas.Customers;

public static class CustomersPermissions
{
    public const string View = "customers.view";
    public const string Manage = "customers.manage";

    public static readonly IReadOnlyList<string> All = [View, Manage];
}
