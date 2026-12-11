// Token issuer: signed JWT access tokens and opaque refresh tokens (only their SHA-256 hash is stored).
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Infrastructure.Security;

internal sealed class JwtTokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    public AccessToken CreateAccessToken(TokenRequest request)
    {
        var jwt = options.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, request.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        if (request.IsPlatformAdmin) claims.Add(new Claim(AppClaimTypes.PlatformAdmin, "true"));
        if (request.CompanyId is { } companyId)
        {
            claims.Add(new Claim(AppClaimTypes.CompanyId, companyId.ToString()));
            if (request.AllBranches)
                claims.Add(new Claim(AppClaimTypes.AllBranches, "true"));
            else
                claims.AddRange((request.AllowedBranchIds ?? []).Select(b => new Claim(AppClaimTypes.AllowedBranch, b.ToString())));
        }
        if (request.BranchId is { } branchId) claims.Add(new Claim(AppClaimTypes.BranchId, branchId.ToString()));
        claims.AddRange((request.Permissions ?? []).Select(p => new Claim(PermissionClaims.ClaimType, p)));

        var expires = clock.GetUtcNow().UtcDateTime.AddMinutes(jwt.AccessTokenMinutes);
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expires);
    }

    public (string Token, string Hash) CreateRefreshToken()
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(48));
        return (token, HashRefreshToken(token));
    }

    public string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
