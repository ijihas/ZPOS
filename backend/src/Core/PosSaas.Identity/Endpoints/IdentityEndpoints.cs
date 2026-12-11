// Endpoints: /api/auth (signup, login, refresh, logout, select-company, pin-login, me), /api/staff and /api/roles.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.Identity.Application;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;

namespace PosSaas.Identity.Endpoints;

internal static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth").WithTags("Auth");

        auth.MapPost("/signup", async (SignupRequest request, AuthService service, HttpContext http, CancellationToken ct) =>
                (await service.SignupAsync(request, ct)).ToSession(http))
            .AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        auth.MapPost("/login", async (LoginRequest request, AuthService service, HttpContext http, CancellationToken ct) =>
                (await service.LoginAsync(request, ct)).ToSession(http))
            .AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        auth.MapPost("/refresh", async (AuthService service, HttpContext http, CancellationToken ct) =>
                (await service.RefreshAsync(RefreshCookie.Read(http), ct)).ToSession(http, clearOnFailure: true))
            .AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        auth.MapPost("/logout", async (AuthService service, HttpContext http, CancellationToken ct) =>
            {
                await service.LogoutAsync(RefreshCookie.Read(http), ct);
                RefreshCookie.Clear(http);
                return TypedResults.NoContent();
            })
            .AllowAnonymous();
        // Phase 2 stub: always 202 for a well-formed email; the reset email comes with the mail service.
        auth.MapPost("/forgot-password", async (ForgotPasswordRequest request, PasswordResetService service, CancellationToken ct) =>
                await service.RequestResetAsync(request, ct) is { IsFailure: true } failed ? failed.Error.ToProblem() : (IResult)TypedResults.Accepted((string?)null))
            .AllowAnonymous().RequireRateLimiting(RateLimitPolicies.Auth);
        auth.MapPost("/select-company", async (SelectCompanyRequest request, AuthService service, HttpContext http, CancellationToken ct) =>
                (await service.SelectCompanyAsync(request, RefreshCookie.Read(http), ct)).ToSession(http))
            .RequireAuthorization();
        auth.MapGet("/me", async (AuthService service, CancellationToken ct) => (await service.MeAsync(ct)).ToHttp())
            .RequireAuthorization();

        // POS quick switch: the device already holds a company token for a branch.
        auth.MapGet("/pin-users", async (AuthService service, CancellationToken ct) => (await service.PinUsersAsync(ct)).ToHttp())
            .RequireAuthorization(AuthPolicies.CompanySelected);
        auth.MapPost("/pin-login", async (PinLoginRequest request, AuthService service, HttpContext http, CancellationToken ct) =>
                (await service.PinLoginAsync(request, RefreshCookie.Read(http), ct)).ToSession(http))
            .RequireAuthorization(AuthPolicies.CompanySelected).RequireRateLimiting(RateLimitPolicies.Auth);
        auth.MapPut("/me/pin", async (SetPinRequest request, StaffService staff, CancellationToken ct) =>
                await staff.MyMembershipIdAsync(ct) is { } id
                    ? (await staff.SetPinAsync(id, request, selfOnly: true, ct)).ToHttp()
                    : StaffService.NotFound.ToProblem())
            .RequireAuthorization(AuthPolicies.CompanySelected);

        var staffGroup = endpoints.MapGroup("/api/staff").WithTags("Staff").RequirePermission(IdentityPermissions.UsersManage);

        staffGroup.MapGet("/", async (StaffService service, CancellationToken ct) => TypedResults.Ok(await service.ListAsync(ct)));
        staffGroup.MapPost("/", async (CreateStaffRequest request, StaffService service, CancellationToken ct) =>
            (await service.CreateAsync(request, ct)).ToCreated(s => $"/api/staff/{s.MembershipId}"));
        staffGroup.MapPut("/{id:guid}", async (Guid id, UpdateStaffRequest request, StaffService service, CancellationToken ct) =>
            (await service.UpdateAsync(id, request, ct)).ToHttp());
        staffGroup.MapPost("/{id:guid}/deactivate", async (Guid id, StaffService service, CancellationToken ct) =>
            (await service.DeactivateAsync(id, ct)).ToHttp());
        staffGroup.MapPost("/{id:guid}/reactivate", async (Guid id, StaffService service, CancellationToken ct) =>
            (await service.ReactivateAsync(id, ct)).ToHttp());
        staffGroup.MapPut("/{id:guid}/pin", async (Guid id, SetPinRequest request, StaffService service, CancellationToken ct) =>
            (await service.SetPinAsync(id, request, selfOnly: false, ct)).ToHttp());

        var roles = endpoints.MapGroup("/api/roles").WithTags("Roles").RequireAuthorization(AuthPolicies.CompanySelected);

        roles.MapGet("/", async (RoleService service, CancellationToken ct) => TypedResults.Ok(await service.ListAsync(ct)));
        roles.MapGet("/permissions", (RoleService service) => TypedResults.Ok(service.Catalogue()));
        roles.MapPut("/{id:guid}/permissions", async (Guid id, UpdateRolePermissionsRequest request, RoleService service, CancellationToken ct) =>
                (await service.UpdatePermissionsAsync(id, request, ct)).ToHttp())
            .RequirePermission(IdentityPermissions.RolesManage);
        roles.MapPut("/{id:guid}/discount", async (Guid id, UpdateRoleDiscountRequest request, RoleService service, CancellationToken ct) =>
                (await service.UpdateDiscountAsync(id, request, ct)).ToHttp())
            .RequirePermission(IdentityPermissions.RolesManage);

        return endpoints;
    }

    /// <summary>200 with the token body and the refresh cookie set; on failure the problem (and, for refresh, a cleared cookie).</summary>
    private static IResult ToSession(this Result<AuthTokensResponse> result, HttpContext http, bool clearOnFailure = false)
    {
        if (result.IsFailure)
        {
            if (clearOnFailure) RefreshCookie.Clear(http);
            return result.Error.ToProblem();
        }
        RefreshCookie.Write(http, result.Value);
        return TypedResults.Ok(result.Value);
    }
}
