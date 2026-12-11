// The refresh token travels only in this httpOnly cookie, scoped to /api/auth, so page scripts can never read it (D-017).
using Microsoft.AspNetCore.Http;
using PosSaas.Identity.Application;

namespace PosSaas.Identity.Endpoints;

public static class RefreshCookie
{
    public const string Name = "possaas_rt";
    public const string Path = "/api/auth";

    public static string? Read(HttpContext http) => http.Request.Cookies.TryGetValue(Name, out var value) && value.Length > 0 ? value : null;

    /// <summary>A persistent cookie lasts as long as the refresh token; otherwise it ends with the browser session.</summary>
    public static void Write(HttpContext http, AuthTokensResponse tokens) =>
        http.Response.Cookies.Append(Name, tokens.RefreshToken, Options(http, tokens.Persistent ? tokens.RefreshTokenExpiresAt : null));

    public static void Clear(HttpContext http) => http.Response.Cookies.Delete(Name, Options(http, null));

    private static CookieOptions Options(HttpContext http, DateTime? expires) => new()
    {
        HttpOnly = true,
        // Browsers accept Secure cookies on http://localhost, so this holds in development too.
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expires,
        IsEssential = true,
    };
}
