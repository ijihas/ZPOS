// Permission keys owned by the companies (tenancy) module, with their default roles (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Tenancy;

public static class TenancyPermissions
{
    public const string BranchesManage = "branches.manage";
    public const string CompanySettingsManage = "settings.company.manage";
    public const string BillingManage = "billing.manage";
    public const string CompanyDelete = "company.delete";
    public const string VoucherSeriesManage = "company.voucher_series.manage";
    public const string FinancialYearManage = "company.financial_year.manage";
    public const string FinancialYearClose = "company.financial_year.close";
    // Names used by the voucher-series and financial-year endpoints.
    public const string BranchManage = BranchesManage;
    public const string SettingsManage = CompanySettingsManage;

    public static readonly PermissionDefinition[] Definitions =
    [
        new(BranchesManage, "company", []),
        new(CompanySettingsManage, "company", []),
        new(BillingManage, "company", [], OwnerOnly: true),
        new(CompanyDelete, "company", [], OwnerOnly: true),
        new(VoucherSeriesManage, "company", []),
        new(FinancialYearManage, "company", []),
        new(FinancialYearClose, "company", [], OwnerOnly: true),
    ];
}
