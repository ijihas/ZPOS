// Port implemented by Identity: a session (access token + refresh cookie) with a company selected.
namespace PosSaas.Tenancy.Application;

public interface ICompanySessionIssuer
{
    /// <summary>
    /// Signs the user into <paramref name="companyId"/> at its default branch, replacing the caller's current session.
    /// Returns the token response body; the refresh token is written as a cookie on the current HTTP response.
    /// </summary>
    Task<object> SignInToCompanyAsync(Guid userId, Guid companyId, CancellationToken cancellationToken = default);
}
