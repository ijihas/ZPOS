// Identity's implementation of the Tenancy port: after a company is created, sign its creator into it (refresh cookie included).
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Identity.Endpoints;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Application;

namespace PosSaas.Identity.Application;

internal sealed class CompanySessionIssuer(AppDbContext db, AuthService auth, IHttpContextAccessor accessor) : ICompanySessionIssuer
{
    public async Task<object> SignInToCompanyAsync(Guid userId, Guid companyId, CancellationToken cancellationToken = default)
    {
        var http = accessor.HttpContext ?? throw new InvalidOperationException("A company session can only be issued during a request.");
        var user = await db.Set<User>().FirstAsync(u => u.Id == userId, cancellationToken);
        var result = await auth.SignInToCompanyAsync(user, companyId, null, RefreshCookie.Read(http), cancellationToken);
        if (result.IsFailure) throw new InvalidOperationException($"The creator could not be signed into the new company: {result.Error.Code}");

        RefreshCookie.Write(http, result.Value);
        return result.Value;
    }
}
