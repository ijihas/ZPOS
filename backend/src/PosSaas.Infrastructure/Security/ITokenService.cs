// Issues access tokens: a user token (no company) after login, a company token after select-company / PIN login.
namespace PosSaas.Infrastructure.Security;

public sealed record TokenRequest(
    Guid UserId,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    IReadOnlyCollection<string>? Permissions = null,
    bool AllBranches = false,
    IReadOnlyCollection<Guid>? AllowedBranchIds = null,
    bool IsPlatformAdmin = false);

public sealed record AccessToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken CreateAccessToken(TokenRequest request);

    /// <summary>A new opaque refresh token (returned to the client once) and its SHA-256 hash (stored).</summary>
    (string Token, string Hash) CreateRefreshToken();

    string HashRefreshToken(string token);
}
