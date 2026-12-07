// Resolves the user and selected company from the JWT; rejects tokens whose user is not an active member.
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
            if (!Guid.TryParse(companyClaim, out var companyId)
                || !await access.IsActiveMemberAsync(userId, companyId, context.RequestAborted))
            {
                await Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Company access denied",
                        detail: "You are not an active member of this company, or the company is suspended.")
                    .ExecuteAsync(context);
                return;
            }

            Guid? branchId = Guid.TryParse(user.FindFirst(AppClaimTypes.BranchId)?.Value, out var b) ? b : null;
            // TODO: verify the branch belongs to the company; allow switching branch via header.
            tenantContext.SetCompany(companyId, branchId);
        }

        await next(context);
    }
}
