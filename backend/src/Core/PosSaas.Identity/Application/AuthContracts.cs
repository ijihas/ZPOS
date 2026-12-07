// Request/response shapes for the auth endpoints.
namespace PosSaas.Identity.Application;

public sealed record RegisterRequest(string Email, string DisplayName, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record SelectCompanyRequest(Guid CompanyId);

/// <summary>CompanyId is null for a user token (after login), set for a company token.</summary>
public sealed record TokenResponse(string AccessToken, Guid UserId, Guid? CompanyId, IReadOnlyList<string> Permissions);
