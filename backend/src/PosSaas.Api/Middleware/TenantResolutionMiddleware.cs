// Resolves user, company and branch scope from the JWT and re-checks them against the database on every request:
// inactive members, suspended companies and branches the member can no longer use are rejected with 403.
using Microsoft.IdentityModel.JsonWebTokens;
using PosSaas.Identity.Application;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Api.Middleware;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, TenantContext tenantContext, CompanyAccessService access)
    {
        var user = context.User;
        if (user.Identity?.IsAuthenticated != true
            || !Guid.TryParse(user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
        {
            await next(context);
            return;
        }

        tenantContext.SetUser(userId);

        var companyClaim = user.FindFirst(AppClaimTypes.CompanyId)?.Value;
        if (companyClaim is not null)
        {
            var membership = Guid.TryParse(companyClaim, out var companyId)
                ? await access.GetAccessAsync(userId, companyId, context.RequestAborted)
                : null;
            if (membership is null)
            {
                await Deny(context, "company.access_denied",
                    "You are not an active member of this company, or the company is suspended.");
                return;
            }

            Guid? branchId = null;
            if (user.FindFirst(AppClaimTypes.BranchId)?.Value is { } branchClaim)
            {
                if (!Guid.TryParse(branchClaim, out var parsed) || !await access.CanUseBranchAsync(membership, parsed, context.RequestAborted))
                {
                    await Deny(context, "branch.access_denied", "You no longer have access to this branch. Select the company again.");
                    return;
                }
                branchId = parsed;
            }

            // Scope comes from the database, not the token, so access changes apply immediately.
            tenantContext.SetCompany(companyId, branchId, membership.AllBranches, membership.BranchIds);
        }

        await next(context);
    }

    private static Task Deny(HttpContext context, string code, string detail) =>
        Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: detail,
                extensions: new Dictionary<string, object?> { ["code"] = code })
            .ExecuteAsync(context);
}
