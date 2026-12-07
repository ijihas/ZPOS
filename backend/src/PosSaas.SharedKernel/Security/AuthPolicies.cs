// Authorization policy names and JWT claim types shared by every module.
namespace PosSaas.SharedKernel.Security;

public static class AuthPolicies
{
    /// <summary>Requires a token issued by /api/auth/select-company (carries company_id).</summary>
    public const string CompanySelected = "company-selected";
}

public static class AppClaimTypes
{
    public const string CompanyId = "company_id";
    public const string BranchId = "branch_id";
}
