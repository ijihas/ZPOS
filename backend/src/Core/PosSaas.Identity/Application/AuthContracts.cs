// Request/response shapes for /api/auth.
namespace PosSaas.Identity.Application;

public sealed record SignupRequest(string FullName, string Email, string Phone, string Password, string? PreferredLanguage = null);

/// <summary><see cref="Login"/> is an email address or a staff username.</summary>
public sealed record LoginRequest(string Login, string Password);

public sealed record RefreshRequest(string RefreshToken);

/// <summary>BranchId is optional (default: head office or first accessible). RefreshToken, when sent, is revoked.</summary>
public sealed record SelectCompanyRequest(Guid CompanyId, Guid? BranchId = null, string? RefreshToken = null);

public sealed record PinLoginRequest(Guid UserId, string Pin);

public sealed record SetPinRequest(string Pin);

/// <summary>CompanyId/BranchId are null for a user token (after login or signup).</summary>
public sealed record AuthTokensResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    Guid UserId,
    Guid? CompanyId,
    Guid? BranchId,
    bool AllBranches,
    IReadOnlyList<Guid> BranchIds,
    IReadOnlyList<string> Permissions,
    bool IsPlatformAdmin);

public sealed record MeCompany(
    Guid Id, string Name, string Code, string Role, Guid? BranchId, bool AllBranches, IReadOnlyList<Guid> BranchIds, IReadOnlyList<string> Permissions);

public sealed record MeResponse(
    Guid Id, string FullName, string? Email, string? Username, string? Phone, string PreferredLanguage, bool IsPlatformAdmin, MeCompany? Company);

public sealed record PinUserResponse(Guid UserId, string FullName, string Role, bool Locked);
