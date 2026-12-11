// Sign-up, login, refresh rotation, logout, company selection, POS PIN switch and "me" (spec 4.1, 4.4).
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Security;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Identity.Application;

public sealed class AuthService(
    AppDbContext db,
    ITenantContext context,
    IPasswordHasher<User> hasher,
    ITokenService tokens,
    TokenIssuer issuer,
    CompanyAccessService access,
    IAuditLog audit,
    TimeProvider clock)
{

    public static readonly Error EmailTaken = Error.Conflict("auth.email_taken", "This email is already registered.");
    public static readonly Error InvalidCredentials = Error.Unauthorized("auth.invalid_credentials", "Email/username or password is incorrect.");
    public static readonly Error InvalidRefreshToken = Error.Unauthorized("auth.refresh_invalid", "The session has expired. Please sign in again.");
    public static readonly Error RefreshTokenReused =
        Error.Unauthorized("auth.refresh_reused", "This session was used elsewhere and has been signed out. Please sign in again.");
    public static readonly Error NotAMember = Error.Forbidden("auth.not_a_member", "You are not an active member of this company, or it is suspended.");
    public static readonly Error BranchDenied = Error.Forbidden("auth.branch_denied", "You do not have access to this branch.");
    public static readonly Error PinRequiresBranch = Error.Conflict("auth.pin_requires_branch", "PIN login needs a device signed in to a branch.");
    public static readonly Error PinNotSet = Error.Forbidden("auth.pin_not_set", "This user has no PIN for this company.");
    public static readonly Error PinLocked = Error.Forbidden("auth.pin_locked", "Too many wrong PINs. Try again later or ask a manager to reset the PIN.");
    public static readonly Error PinInvalidFormat = Error.Validation(new Dictionary<string, string[]> { ["pin"] = ["validation.pin_format"] });

    public static Error PinWrong(int attemptsLeft) =>
        new("auth.pin_invalid", "Wrong PIN.", ErrorType.Forbidden, Args: new Dictionary<string, object?> { ["attemptsLeft"] = attemptsLeft });

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    /// <summary>Spec 4.1 step 1: creates the account only (no company) and signs it in.</summary>
    public async Task<Result<AuthTokensResponse>> SignupAsync(SignupRequest request, CancellationToken ct)
    {
        var email = Normalize(request.Email);
        var phoneCountry = Countries.FindByDialCode(request.PhoneCountryCode);
        var phone = phoneCountry is null ? null : PhoneNumbers.Normalize(phoneCountry, request.Phone);
        var whatsAppCountry = request.WhatsAppSameAsPhone ? phoneCountry : Countries.FindByDialCode(request.WhatsAppCountryCode);
        var whatsApp = request.WhatsAppSameAsPhone ? phone
            : string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? null
            : whatsAppCountry is null ? null : PhoneNumbers.Normalize(whatsAppCountry, request.WhatsAppNumber);
        var referral = string.IsNullOrWhiteSpace(request.ReferralCode) ? null : ReferralCodes.Normalize(request.ReferralCode);

        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(request.BusinessName), "businessName", "validation.required")
            .AddIf(request.BusinessName?.Trim().Length > 200, "businessName", "validation.too_long")
            .AddIf(string.IsNullOrWhiteSpace(request.Email), "email", "validation.required")
            .AddIf(!string.IsNullOrWhiteSpace(request.Email) && !IsEmail(email), "email", "validation.email")
            .AddIf(phoneCountry is null, "phoneCountryCode", "validation.unsupported_country")
            .AddIf(string.IsNullOrWhiteSpace(request.Phone), "phone", "validation.required")
            .AddIf(phoneCountry is not null && !string.IsNullOrWhiteSpace(request.Phone) && phone is null, "phone", "validation.phone")
            .AddIf(!request.WhatsAppSameAsPhone && !string.IsNullOrWhiteSpace(request.WhatsAppNumber) && whatsAppCountry is null,
                "whatsAppCountryCode", "validation.unsupported_country")
            .AddIf(!request.WhatsAppSameAsPhone && whatsAppCountry is not null && !string.IsNullOrWhiteSpace(request.WhatsAppNumber) && whatsApp is null,
                "whatsAppNumber", "validation.phone")
            .AddIf(request.ConfirmPassword != request.Password, "confirmPassword", "validation.password_mismatch")
            .AddIf(!string.IsNullOrWhiteSpace(request.ReferralCode) && referral is null, "referralCode", "validation.referral_code")
            .AddIf(request.PreferredLanguage is { } l && !Languages.Supported.Contains(l), "preferredLanguage", "validation.invalid_value");
        foreach (var rule in PasswordPolicy.Check(request.Password)) errors.Add("password", rule);
        if (errors.ToError() is { } invalid) return invalid;
        if (await db.Set<User>().AnyAsync(u => u.Email == email, ct)) return EmailTaken;

        var businessName = request.BusinessName.Trim();
        var user = new User
        {
            FullName = businessName,
            BusinessName = businessName,
            Email = email,
            PhoneCountryCode = phoneCountry!.DialCode,
            Phone = phone,
            WhatsAppCountryCode = whatsApp is null ? null : whatsAppCountry!.DialCode,
            WhatsAppNumber = whatsApp,
            ReferralCode = referral,
            PreferredLanguage = request.PreferredLanguage ?? Languages.English,
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Add(user);
        audit.RecordPlatform(AuditActions.UserSignedUp, nameof(User), user.Id, new { referralCode = referral }, user.Id);

        var (response, _) = await issuer.IssueAsync(user, null, null, null, persistent: true, ct);
        await db.SaveChangesAsync(ct);
        return response;
    }


    public async Task<Result<AuthTokensResponse>> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var login = Normalize(request.Login);
        var user = await db.Set<User>().FirstOrDefaultAsync(u => (u.Email == login || u.Username == login) && u.Status == UserStatus.Active, ct);
        if (user?.PasswordHash is null) return InvalidCredentials;

        var verified = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? string.Empty);
        if (verified == PasswordVerificationResult.Failed) return InvalidCredentials;
        if (verified == PasswordVerificationResult.SuccessRehashNeeded) user.PasswordHash = hasher.HashPassword(user, request.Password!);

        var (response, _) = await issuer.IssueAsync(user, null, null, null, request.RememberMe, ct);
        await db.SaveChangesAsync(ct);
        return response;
    }

    /// <summary>Rotates the refresh token. Presenting an already-rotated token revokes the whole session family.</summary>
    public async Task<Result<AuthTokensResponse>> RefreshAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return InvalidRefreshToken;
        var hash = tokens.HashRefreshToken(refreshToken);
        var current = await db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (current is null) return InvalidRefreshToken;

        if (current.RevokedAt is not null)
        {
            if (current.ReplacedByTokenId is not null)
            {
                await RevokeFamilyAsync(current.FamilyId, "reuse_detected", ct);
                await db.SaveChangesAsync(ct);
                return RefreshTokenReused;
            }
            return InvalidRefreshToken;
        }
        if (current.ExpiresAt <= Now) return InvalidRefreshToken;

        var user = await db.Set<User>().FirstOrDefaultAsync(u => u.Id == current.UserId && u.Status == UserStatus.Active, ct);
        if (user is null) return InvalidRefreshToken;

        MembershipAccess? membership = null;
        Guid? branchId = null;
        if (current.CompanyId is { } companyId)
        {
            // Re-checked on every refresh: removed members, suspended companies and lost branches end the session.
            membership = await access.GetAccessAsync(user.Id, companyId, ct);
            if (membership is null)
            {
                await RevokeFamilyAsync(current.FamilyId, "access_revoked", ct);
                await db.SaveChangesAsync(ct);
                return NotAMember;
            }
            branchId = current.BranchId is { } b && await access.CanUseBranchAsync(membership, b, ct)
                ? b
                : await access.DefaultBranchAsync(membership, ct);
        }

        var (response, next) = await issuer.IssueAsync(user, membership, branchId, current.FamilyId, current.Persistent, ct);
        current.RevokedAt = Now;
        current.RevokedReason = "rotated";
        current.ReplacedByTokenId = next.Id;
        await db.SaveChangesAsync(ct);
        return response;
    }

    /// <summary>Ends the session the refresh token belongs to. Always succeeds (no token oracle).</summary>
    public async Task LogoutAsync(string? refreshToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var hash = tokens.HashRefreshToken(refreshToken);
        var token = await db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null) return;
        await RevokeFamilyAsync(token.FamilyId, "logout", ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task<Result<AuthTokensResponse>> SelectCompanyAsync(SelectCompanyRequest request, string? currentRefreshToken, CancellationToken ct)
    {
        var user = await CurrentUserAsync(ct);
        if (user is null) return InvalidCredentials;
        return await SignInToCompanyAsync(user, request.CompanyId, request.BranchId, currentRefreshToken, ct);
    }

    /// <summary>
    /// Issues a company session for <paramref name="user"/> and ends the session the device held before (its refresh
    /// token is revoked; "Remember me" carries over).
    /// </summary>
    public async Task<Result<AuthTokensResponse>> SignInToCompanyAsync(
        User user, Guid companyId, Guid? requestedBranchId, string? currentRefreshToken, CancellationToken ct)
    {
        var membership = await access.GetAccessAsync(user.Id, companyId, ct);
        if (membership is null) return NotAMember;

        Guid? branchId;
        if (requestedBranchId is { } requested)
        {
            if (!await access.CanUseBranchAsync(membership, requested, ct)) return BranchDenied;
            branchId = requested;
        }
        else
        {
            branchId = await access.DefaultBranchAsync(membership, ct);
        }

        var persistent = await EndDeviceSessionAsync(currentRefreshToken, "company_selected", ct);
        var (response, _) = await issuer.IssueAsync(user, membership, branchId, null, persistent, ct);
        await db.SaveChangesAsync(ct);
        return response;
    }

    /// <summary>Switches the POS device to another staff member of the same company and branch (spec 4.4).</summary>
    public async Task<Result<AuthTokensResponse>> PinLoginAsync(PinLoginRequest request, string? currentRefreshToken, CancellationToken ct)
    {
        if (!PinPolicy.IsValidFormat(request.Pin)) return PinInvalidFormat;
        if (context.BranchId is not { } branchId) return PinRequiresBranch;

        var membership = await db.Set<UserCompanyMembership>()
            .FirstOrDefaultAsync(m => m.UserId == request.UserId && m.CompanyId == context.TenantId, ct);
        var target = membership is null ? null : await access.GetAccessAsync(request.UserId, context.TenantId, ct);
        if (membership is null || target is null || !await access.CanUseBranchAsync(target, branchId, ct)) return NotAMember;

        var user = await db.Set<User>().FirstAsync(u => u.Id == request.UserId, ct);
        var matches = membership.PinHash is not null && !PinPolicy.IsLocked(membership, Now)
            && hasher.VerifyHashedPassword(user, membership.PinHash, request.Pin) != PasswordVerificationResult.Failed;

        var check = PinPolicy.Register(membership, matches, Now);
        if (check != PinCheck.Success)
        {
            await db.SaveChangesAsync(ct);
            return check switch
            {
                PinCheck.NotSet => PinNotSet,
                PinCheck.LockedOut => PinLocked,
                _ => PinWrong(PinPolicy.MaxFailedAttempts - membership.PinFailedAttempts),
            };
        }

        var persistent = await EndDeviceSessionAsync(currentRefreshToken, "pin_switch", ct);
        var (response, _) = await issuer.IssueAsync(user, target, branchId, null, persistent, ct);
        await db.SaveChangesAsync(ct);
        return response;
    }

    /// <summary>Staff who can switch in on this device: active members with a PIN and access to the device's branch.</summary>
    public async Task<Result<List<PinUserResponse>>> PinUsersAsync(CancellationToken ct)
    {
        if (context.BranchId is not { } branchId) return PinRequiresBranch;

        var rows = await (from m in db.Set<UserCompanyMembership>()
                          join u in db.Set<User>() on m.UserId equals u.Id
                          join r in db.Set<Role>() on m.RoleId equals r.Id
                          where m.CompanyId == context.TenantId && m.IsActive && m.PinHash != null && u.Status == UserStatus.Active
                                && (m.AllBranches || db.Set<UserBranchAccess>().Any(a => a.MembershipId == m.Id && a.BranchId == branchId))
                          orderby u.FullName
                          select new { u.Id, u.FullName, Role = r.Name, m.PinLockedUntil }).ToListAsync(ct);
        return rows.Select(r => new PinUserResponse(r.Id, r.FullName, r.Role, r.PinLockedUntil > Now)).ToList();
    }

    public async Task<Result<MeResponse>> MeAsync(CancellationToken ct)
    {
        var user = await CurrentUserAsync(ct);
        if (user is null) return InvalidCredentials;

        MeCompany? company = null;
        if (context.HasCompany && await access.GetAccessAsync(user.Id, context.TenantId, ct) is { } membership)
        {
            var c = await db.Set<Company>().FirstAsync(x => x.Id == context.TenantId, ct);
            company = new MeCompany(c.Id, c.Name, c.Code, membership.RoleName, context.BranchId, membership.AllBranches,
                membership.BranchIds, await access.GetPermissionsAsync(membership, ct), membership.MaxDiscountPercent);
        }

        var companyCount = await db.Set<UserCompanyMembership>().CountAsync(m => m.UserId == user.Id && m.IsActive, ct);
        return new MeResponse(user.Id, user.FullName, user.BusinessName, user.Email, user.EmailVerified, user.Username,
            user.PhoneCountryCode, user.Phone, user.WhatsAppCountryCode, user.WhatsAppNumber, user.PreferredLanguage, user.IsPlatformAdmin,
            companyCount, company);
    }

    /// <summary>Revokes the user's active sessions in a company (used when a membership is deactivated).</summary>
    public async Task RevokeCompanySessionsAsync(Guid userId, Guid companyId, string reason, CancellationToken ct)
    {
        var active = await db.Set<RefreshToken>().Where(t => t.UserId == userId && t.CompanyId == companyId && t.RevokedAt == null).ToListAsync(ct);
        active.ForEach(t => { t.RevokedAt = Now; t.RevokedReason = reason; });
    }

    /// <summary>Revokes the refresh token the device held (if any) and returns whether that session was persistent.</summary>
    private async Task<bool> EndDeviceSessionAsync(string? refreshToken, string reason, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return true;
        var hash = tokens.HashRefreshToken(refreshToken);
        var previous = await db.Set<RefreshToken>().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (previous is null) return true;
        if (previous.RevokedAt is null)
        {
            previous.RevokedAt = Now;
            previous.RevokedReason = reason;
        }
        return previous.Persistent;
    }

    private async Task RevokeFamilyAsync(Guid familyId, string reason, CancellationToken ct)
    {
        var family = await db.Set<RefreshToken>().Where(t => t.FamilyId == familyId && t.RevokedAt == null).ToListAsync(ct);
        family.ForEach(t => { t.RevokedAt = Now; t.RevokedReason = reason; });
    }

    private Task<User?> CurrentUserAsync(CancellationToken ct) => context.UserId is { } id
        ? db.Set<User>().FirstOrDefaultAsync(u => u.Id == id && u.Status == UserStatus.Active, ct)
        : Task.FromResult<User?>(null);

    public static string Normalize(string? value) => (value ?? string.Empty).Trim().ToLowerInvariant();

    public static bool IsEmail(string value) =>
        value.Length is > 3 and <= 256 && value.IndexOf('@') is var at && at > 0 && value.IndexOf('.', at) > at + 1 && !value.EndsWith('.')
        && !value.Contains(' ');
}
