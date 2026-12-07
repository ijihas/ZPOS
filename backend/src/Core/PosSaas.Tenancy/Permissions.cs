// Permission keys owned by the companies (tenancy) module.
namespace PosSaas.Tenancy;

public static class TenancyPermissions
{
    public const string BranchManage = "company.branch.manage";
    public const string SettingsManage = "company.settings.manage";

    public static readonly IReadOnlyList<string> All = [BranchManage, SettingsManage];
}
