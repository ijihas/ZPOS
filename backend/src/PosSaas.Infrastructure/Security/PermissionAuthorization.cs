// Dynamic "permission:<key>" policies: satisfied when the token carries the permission or "*" (spec 4.3).
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Infrastructure.Security;

public sealed record PermissionRequirement(string Permission) : IAuthorizationRequirement;

internal sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        var granted = context.User.FindAll(PermissionClaims.ClaimType).Select(c => c.Value);
        if (PermissionClaims.Grants(granted, requirement.Permission)) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}

/// <summary>Builds "permission:*" policies on demand; every other name falls back to the registered policies.</summary>
internal sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(AuthPolicies.PermissionPrefix, StringComparison.Ordinal))
            return await base.GetPolicyAsync(policyName);

        return new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(policyName[AuthPolicies.PermissionPrefix.Length..]))
            .Build();
    }
}
