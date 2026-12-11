// Request/response shapes for /api/auth. The refresh token never appears in a body: it travels in an httpOnly cookie
// (see RefreshCookie).
using System.Text.Json.Serialization;

namespace PosSaas.Identity.Application;

/// <summary>Spec 4.1 step 1: account information only; no company is created.</summary>
public sealed record SignupRequest(
    string BusinessName,
    string Email,
    string PhoneCountryCode,
    string Phone,
    string Password,
    string ConfirmPassword,
    bool WhatsAppSameAsPhone = true,
    string? WhatsAppCountryCode = null,
    string? WhatsAppNumber = null,
    string? ReferralCode = null,
    string? PreferredLanguage = null);

/// <summary><see cref="Login"/> is an email address or a staff username. Without RememberMe the refresh cookie ends with the browser session.</summary>
public sealed record LoginRequest(string Login, string Password, bool RememberMe = true);

/// <summary>BranchId is optional (default: head office or first accessible).</summary>
public sealed record SelectCompanyRequest(Guid CompanyId, Guid? BranchId = null);

public sealed record PinLoginRequest(Guid UserId, string Pin);

public sealed record SetPinRequest(string Pin);

/// <summary>CompanyId/BranchId are null for a user token (after login or signup).</summary>
public sealed record AuthTokensResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    [property: JsonIgnore] string RefreshToken,
    DateTime RefreshTokenExpiresAt,
    [property: JsonIgnore] bool Persistent,
    Guid UserId,
    Guid? CompanyId,
    Guid? BranchId,
    bool AllBranches,
    IReadOnlyList<Guid> BranchIds,
    IReadOnlyList<string> Permissions,
    bool IsPlatformAdmin);

public sealed record MeCompany(
    Guid Id, string Name, string Code, string Role, Guid? BranchId, bool AllBranches, IReadOnlyList<Guid> BranchIds, IReadOnlyList<string> Permissions,
    decimal MaxDiscountPercent);

/// <summary>FullName is the display name (the business name for an account that signed up; the person's name for staff).</summary>
public sealed record MeResponse(
    Guid Id,
    string FullName,
    string? BusinessName,
    string? Email,
    bool EmailVerified,
    string? Username,
    string? PhoneCountryCode,
    string? Phone,
    string? WhatsAppCountryCode,
    string? WhatsAppNumber,
    string PreferredLanguage,
    bool IsPlatformAdmin,
    int CompanyCount,
    MeCompany? Company);

public sealed record PinUserResponse(Guid UserId, string FullName, string Role, bool Locked);
