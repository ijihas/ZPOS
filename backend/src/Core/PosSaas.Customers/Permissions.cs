// Permission keys owned by the "customers" module, with the system roles that get them by default (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Customers;

public static class CustomersPermissions
{
    public const string View = "customers.view";
    public const string Manage = "customers.manage";

    /// <summary>Set or remove a customer's credit (khata) limit.</summary>
    public const string CreditLimit = "customers.credit_limit";

    public static readonly PermissionDefinition[] Definitions =
    [
        new(View, "customers", [SystemRole.Manager, SystemRole.Cashier, SystemRole.Waiter, SystemRole.Staff]),
        new(Manage, "customers", [SystemRole.Manager, SystemRole.Cashier]),
        new(CreditLimit, "customers", [SystemRole.Manager]),
    ];
}
