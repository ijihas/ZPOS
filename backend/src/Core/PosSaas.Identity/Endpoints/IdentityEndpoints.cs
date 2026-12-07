// Auth endpoints under /api/auth: register, login (user token) and select-company (company token). Placeholder logic.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Application;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Security;
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Endpoints;

internal static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", Register).AllowAnonymous();
        group.MapPost("/login", Login).AllowAnonymous();
        group.MapPost("/select-company", SelectCompany).RequireAuthorization();

        return endpoints;
    }

    private static async Task<Results<Ok<TokenResponse>, ValidationProblem, Conflict<ProblemHttpResult>>> Register(
        RegisterRequest request, AppDbContext db, IPasswordHasher<User> hasher, ITokenService tokens, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["Email is required and password must be at least 8 characters."],
            });
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Set<User>().AnyAsync(u => u.Email == email, ct))
        {
            return TypedResults.Conflict(TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is already registered."));
        }

        var user = new User { Email = email, DisplayName = request.DisplayName.Trim() };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Add(user);
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(UserToken(user.Id, tokens));
    }

    private static async Task<Results<Ok<TokenResponse>, UnauthorizedHttpResult>> Login(
        LoginRequest request, AppDbContext db, IPasswordHasher<User> hasher, ITokenService tokens, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Email == email && u.IsActive, ct);
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(UserToken(user.Id, tokens));
    }

    private static async Task<Results<Ok<TokenResponse>, ProblemHttpResult>> SelectCompany(
        SelectCompanyRequest request, ITenantContext context, CompanyAccessService access, ITokenService tokens, CancellationToken ct)
    {
        var userId = context.UserId!.Value;
        var permissions = await access.GetPermissionsAsync(userId, request.CompanyId, ct);
        if (permissions is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Not a member of this company",
                detail: "You are not an active member of the selected company, or the company is suspended.");
        }

        // TODO: include the user's default branch (head office) as branch_id.
        var token = tokens.CreateAccessToken(new TokenRequest(userId, request.CompanyId, Permissions: permissions));
        return TypedResults.Ok(new TokenResponse(token, userId, request.CompanyId, permissions));
    }

    private static TokenResponse UserToken(Guid userId, ITokenService tokens) =>
        new(tokens.CreateAccessToken(new TokenRequest(userId)), userId, null, []);
}
