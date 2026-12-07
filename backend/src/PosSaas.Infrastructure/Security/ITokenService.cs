// Issues access tokens: a user token (no company) after login, a company token after select-company.
namespace PosSaas.Infrastructure.Security;

public sealed record TokenRequest(
    Guid UserId,
    Guid? CompanyId = null,
    Guid? BranchId = null,
    IReadOnlyCollection<string>? Permissions = null);

public interface ITokenService
{
    string CreateAccessToken(TokenRequest request);
}
