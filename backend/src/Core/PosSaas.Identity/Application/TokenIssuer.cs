// Issues an access token plus a stored refresh token for a user, optionally inside a company and branch.
using Microsoft.Extensions.Options;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Security;

namespace PosSaas.Identity.Application;

public sealed class TokenIssuer(
    AppDbContext db,
    ITokenService tokens,
    CompanyAccessService access,
    IOptions<JwtOptions> options,
    TimeProvider clock)
{
    /// <summary>Stages the refresh token in the unit of work; the caller saves. Returns the stored token too, for rotation.</summary>
    public async Task<(AuthTokensResponse Response, RefreshToken Stored)> IssueAsync(
        User user, MembershipAccess? membership, Guid? branchId, Guid? familyId, bool persistent, CancellationToken ct)
    {
        var permissions = membership is null ? [] : await access.GetPermissionsAsync(membership, ct);
        var accessToken = tokens.CreateAccessToken(new TokenRequest(
            user.Id, membership?.CompanyId, branchId, permissions,
            membership?.AllBranches ?? false, membership?.TokenBranchIds, user.IsPlatformAdmin));

        var (refresh, hash) = tokens.CreateRefreshToken();
        var stored = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = hash,
            FamilyId = familyId ?? Guid.CreateVersion7(),
            CompanyId = membership?.CompanyId,
            BranchId = branchId,
            ExpiresAt = clock.GetUtcNow().UtcDateTime.AddDays(options.Value.RefreshTokenDays),
            Persistent = persistent,
        };
        db.Add(stored);

        return (new AuthTokensResponse(
            accessToken.Token, accessToken.ExpiresAt, refresh, stored.ExpiresAt, persistent, user.Id, membership?.CompanyId, branchId,
            membership?.AllBranches ?? false, membership?.TokenBranchIds ?? [], permissions, user.IsPlatformAdmin), stored);
    }
}
