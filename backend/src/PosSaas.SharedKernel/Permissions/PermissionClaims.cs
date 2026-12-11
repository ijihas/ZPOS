// Permission metadata: the claim type, the wildcard, and RequirePermission() for endpoints and groups.
using Microsoft.AspNetCore.Builder;
using PosSaas.SharedKernel.Security;

namespace PosSaas.SharedKernel.Permissions;

public static class PermissionClaims
{
    /// <summary>Claim type under which granted permissions are carried in the JWT.</summary>
    public const string ClaimType = "permission";

    /// <summary>Granted to the Owner role: every permission.</summary>
    public const string All = "*";

    public static bool Grants(IEnumerable<string> granted, string permission) =>
        granted.Any(p => p == All || p == permission);
}

public static class PermissionEndpointExtensions
{
    /// <summary>Requires a selected company and the permission (or "*") in the caller's token.</summary>
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(AuthPolicies.CompanySelected, AuthPolicies.PermissionPrefix + permission);
}
