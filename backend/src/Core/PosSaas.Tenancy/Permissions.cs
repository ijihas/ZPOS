// Permission keys owned by the companies (tenancy) module.
namespace PosSaas.Tenancy;

public static class TenancyPermissions
{
    public const string BranchManage = "company.branch.manage";
    public const string SettingsManage = "company.settings.manage";
    public const string VoucherSeriesManage = "company.voucher_series.manage";
    public const string FinancialYearManage = "company.financial_year.manage";
    public const string FinancialYearClose = "company.financial_year.close";

    public static readonly IReadOnlyList<string> All =
        [BranchManage, SettingsManage, VoucherSeriesManage, FinancialYearManage, FinancialYearClose];
}
