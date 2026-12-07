// Token issuer for user and company tokens; refresh tokens and key rotation come later with the Identity module.
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Infrastructure.Security;

internal sealed class JwtTokenService(IOptions<JwtOptions> options) : ITokenService
{
    public string CreateAccessToken(TokenRequest request)
    {
        var jwt = options.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, request.UserId.ToString()),
        };
        if (request.CompanyId is { } companyId)
        {
            claims.Add(new Claim(AppClaimTypes.CompanyId, companyId.ToString()));
        }
        if (request.BranchId is { } branchId)
        {
            claims.Add(new Claim(AppClaimTypes.BranchId, branchId.ToString()));
        }
        claims.AddRange((request.Permissions ?? []).Select(p => new Claim(PermissionAttribute.ClaimType, p)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(jwt.AccessTokenMinutes),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
