// Authorization policy names, rate-limit policy names and JWT claim types shared by every module.
namespace PosSaas.SharedKernel.Security;

public static class AuthPolicies
{
    /// <summary>Requires a token issued by /api/auth/select-company (carries company_id).</summary>
    public const string CompanySelected = "company-selected";

    /// <summary>Requires the platform_admin claim (IsPlatformAdmin users); used by /api/admin/*.</summary>
    public const string PlatformAdmin = "platform-admin";

    /// <summary>Prefix of dynamic permission policies: "permission:laundry.order.create".</summary>
    public const string PermissionPrefix = "permission:";
}

public static class RateLimitPolicies
{
    /// <summary>Per-IP limit on login, signup, refresh and PIN login.</summary>
    public const string Auth = "auth";
}

public static class AppClaimTypes
{
    public const string CompanyId = "company_id";
    public const string BranchId = "branch_id";

    /// <summary>"true" when the membership covers every branch (head office visibility).</summary>
    public const string AllBranches = "all_branches";

    /// <summary>One claim per accessible branch when <see cref="AllBranches"/> is absent.</summary>
    public const string AllowedBranch = "allowed_branch";

    public const string PlatformAdmin = "platform_admin";
}
