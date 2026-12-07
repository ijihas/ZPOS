// Permission keys owned by the companies (tenancy) module, with their default roles (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Tenancy;

public static class TenancyPermissions
{
    public const string BranchesManage = "branches.manage";
    public const string CompanySettingsManage = "settings.company.manage";
    public const string BillingManage = "billing.manage";
    public const string CompanyDelete = "company.delete";

    public static readonly PermissionDefinition[] Definitions =
    [
        new(BranchesManage, "company", []),
        new(CompanySettingsManage, "company", []),
        new(BillingManage, "company", [], OwnerOnly: true),
        new(CompanyDelete, "company", [], OwnerOnly: true),
    ];
}
