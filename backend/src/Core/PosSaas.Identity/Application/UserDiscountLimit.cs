// IUserDiscountLimit from the user's role in the selected company (Role.MaxDiscountPercent; Owner = 100).
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Pricing;

namespace PosSaas.Identity.Application;

internal sealed class UserDiscountLimit(ITenantContext context, CompanyAccessService access) : IUserDiscountLimit
{
    public async Task<decimal> MaxDiscountPercentAsync(CancellationToken ct = default)
    {
        if (context.UserId is not { } userId || !context.HasCompany) return 0m;
        return await access.GetAccessAsync(userId, context.TenantId, ct) is { } membership ? membership.MaxDiscountPercent : 0m;
    }
}
