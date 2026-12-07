// Permission keys owned by the "reports" module, with the system roles that get them by default (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Reports;

public static class ReportsPermissions
{
    public const string View = "reports.view";
    public const string ViewOwn = "reports.view_own";
    public const string ViewAllBranches = "reports.view_all_branches";
    public const string Export = "reports.export";

    public static readonly PermissionDefinition[] Definitions =
    [
        new(View, "reports", [SystemRole.Manager]),
        new(ViewOwn, "reports", [SystemRole.Manager, SystemRole.Cashier]),
        new(ViewAllBranches, "reports", [SystemRole.Manager]),
        new(Export, "reports", [SystemRole.Manager]),
    ];
}
