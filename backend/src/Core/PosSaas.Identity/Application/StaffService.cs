// Staff of the selected company (spec 4.3): create or invite, role and branch assignment, PIN, deactivate; plan MaxUsers.
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Identity.Application;

public sealed record StaffResponse(
    Guid MembershipId,
    Guid UserId,
    string FullName,
    string? Email,
    string? Username,
    string? Phone,
    Guid RoleId,
    string Role,
    bool IsOwner,
    bool AllBranches,
    IReadOnlyList<Guid> BranchIds,
    bool IsActive,
    bool HasPin,
    bool PinLocked,
    DateTime JoinedAt);

/// <summary>Email invites an existing user (or creates one); Username creates a staff login without email.</summary>
public sealed record CreateStaffRequest(
    string FullName,
    Guid RoleId,
    string? Email = null,
    string? Username = null,
    string? Phone = null,
    string? Password = null,
    string? Pin = null,
    bool AllBranches = false,
    IReadOnlyList<Guid>? BranchIds = null);

public sealed record UpdateStaffRequest(Guid RoleId, bool AllBranches, IReadOnlyList<Guid>? BranchIds = null);

public sealed partial class StaffService(
    AppDbContext db,
    ITenantContext context,
    IPasswordHasher<User> hasher,
    ICompanySubscriptions subscriptions,
    AuthService auth,
    IAuditLog audit,
    TimeProvider clock)
{
    public static readonly Error NotFound = Error.NotFound("staff.not_found", "Staff member not found.");
    public static readonly Error RoleNotFound = Error.NotFound("role.not_found", "Role not found.");
    public static readonly Error AlreadyMember = Error.Conflict("staff.already_member", "This person is already a member of the company.");
    public static readonly Error UsernameTaken = Error.Conflict("auth.username_taken", "This username is already taken.");
    public static readonly Error BranchNotFound = Error.Validation(new Dictionary<string, string[]> { ["branchIds"] = ["validation.unknown_branch"] });

    public static Error LimitReached(int max) =>
        Error.Conflict("plan.user_limit", $"Your plan allows {max} active users.", new Dictionary<string, object?> { ["max"] = max });

    private Guid CompanyId => context.TenantId;

    public async Task<List<StaffResponse>> ListAsync(CancellationToken ct)
    {
        var members = await Members().ToListAsync(ct);
        return await DescribeAsync(members, ct);
    }

    public async Task<Result<StaffResponse>> CreateAsync(CreateStaffRequest request, CancellationToken ct)
    {
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : AuthService.Normalize(request.Email);
        var username = string.IsNullOrWhiteSpace(request.Username) ? null : AuthService.Normalize(request.Username);
        var branchIds = (request.BranchIds ?? []).Distinct().ToList();

        var invalid = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(request.FullName), "fullName", "validation.required")
            .AddIf(request.FullName?.Trim().Length > 200, "fullName", "validation.too_long")
            .AddIf(email is null && username is null, "email", "validation.email_or_username")
            .AddIf(email is not null && !AuthService.IsEmail(email), "email", "validation.email")
            .AddIf(username is not null && !UsernamePattern().IsMatch(username), "username", "validation.username")
            .AddIf(request.Password is { } p && p.Length < AuthService.MinPasswordLength, "password", "validation.password_too_short")
            .AddIf(request.Pin is not null && !PinPolicy.IsValidFormat(request.Pin), "pin", "validation.pin_format")
            .AddIf(!request.AllBranches && branchIds.Count == 0, "branchIds", "validation.required")
            .ToError();
        if (invalid is not null) return invalid;

        var role = await db.Set<Role>().FirstOrDefaultAsync(r => r.Id == request.RoleId, ct);
        if (role is null) return RoleNotFound;
        if (await CheckBranchesAsync(branchIds, ct) is { } badBranches) return badBranches;

        var actor = await ActorAsync(ct);
        if (StaffRules.CanAssign(actor, targetIsOwner: false, role.IsOwner, request.AllBranches, branchIds) is { IsFailure: true } denied)
            return denied.Error;
        if (await CheckUserLimitAsync(ct) is { } limit) return limit;

        User? user = null;
        if (email is not null) user = await db.Set<User>().FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null && username is not null && await db.Set<User>().AnyAsync(u => u.Username == username, ct)) return UsernameTaken;
        if (user is not null && await db.Set<UserCompanyMembership>().AnyAsync(m => m.UserId == user.Id && m.CompanyId == CompanyId, ct))
            return AlreadyMember;

        if (user is null)
        {
            user = new User { FullName = request.FullName.Trim(), Email = email, Username = username, Phone = request.Phone?.Trim() };
            if (request.Password is not null) user.PasswordHash = hasher.HashPassword(user, request.Password);
            db.Add(user);
        }

        var membership = new UserCompanyMembership
        {
            UserId = user.Id,
            CompanyId = CompanyId,
            RoleId = role.Id,
            AllBranches = request.AllBranches,
            JoinedAt = clock.GetUtcNow().UtcDateTime,
        };
        if (request.Pin is not null) PinPolicy.Reset(membership, hasher.HashPassword(user, request.Pin));
        db.Add(membership);
        ReplaceBranchAccess(membership.Id, request.AllBranches ? [] : branchIds, []);

        audit.Record(AuditActions.StaffCreated, nameof(UserCompanyMembership), membership.Id,
            new { user.Id, user.FullName, role = role.Name, request.AllBranches, branchIds, invitedExisting = user.CreatedAt != default });
        await db.SaveChangesAsync(ct);
        return (await DescribeAsync([membership], ct))[0];
    }

    public async Task<Result<StaffResponse>> UpdateAsync(Guid membershipId, UpdateStaffRequest request, CancellationToken ct)
    {
        var branchIds = (request.BranchIds ?? []).Distinct().ToList();
        if (new ValidationErrors().AddIf(!request.AllBranches && branchIds.Count == 0, "branchIds", "validation.required").ToError() is { } invalid)
            return invalid;

        if (await Members().FirstOrDefaultAsync(m => m.Id == membershipId, ct) is not { } membership) return NotFound;
        var role = await db.Set<Role>().FirstOrDefaultAsync(r => r.Id == request.RoleId, ct);
        if (role is null) return RoleNotFound;
        if (await CheckBranchesAsync(branchIds, ct) is { } badBranches) return badBranches;

        var currentRole = await db.Set<Role>().FirstAsync(r => r.Id == membership.RoleId, ct);
        var actor = await ActorAsync(ct);
        if (StaffRules.CanAssign(actor, currentRole.IsOwner, role.IsOwner, request.AllBranches, branchIds) is { IsFailure: true } denied)
            return denied.Error;
        if (currentRole.IsOwner && !role.IsOwner && membership.IsActive
            && StaffRules.CanRemoveOwner(await ActiveOwnerCountAsync(ct)) is { IsFailure: true } lastOwner)
            return lastOwner.Error;

        var before = new { role = currentRole.Name, membership.AllBranches, branchIds = await BranchIdsOfAsync(membership.Id, ct) };
        membership.RoleId = role.Id;
        membership.AllBranches = request.AllBranches;
        ReplaceBranchAccess(membership.Id, request.AllBranches ? [] : branchIds, await AccessRowsAsync(membership.Id, ct));

        audit.Record(AuditActions.StaffUpdated, nameof(UserCompanyMembership), membership.Id,
            new { before, after = new { role = role.Name, request.AllBranches, branchIds } });
        await db.SaveChangesAsync(ct);
        return (await DescribeAsync([membership], ct))[0];
    }

    public async Task<Result<StaffResponse>> DeactivateAsync(Guid membershipId, CancellationToken ct)
    {
        if (await Members().FirstOrDefaultAsync(m => m.Id == membershipId, ct) is not { } membership) return NotFound;
        if (!membership.IsActive) return (await DescribeAsync([membership], ct))[0];

        var role = await db.Set<Role>().FirstAsync(r => r.Id == membership.RoleId, ct);
        var actor = await ActorAsync(ct);
        if (StaffRules.CanDeactivate(actor, membership.UserId, role.IsOwner) is { IsFailure: true } denied) return denied.Error;
        if (role.IsOwner && StaffRules.CanRemoveOwner(await ActiveOwnerCountAsync(ct)) is { IsFailure: true } lastOwner) return lastOwner.Error;

        membership.IsActive = false;
        await auth.RevokeCompanySessionsAsync(membership.UserId, CompanyId, "membership_deactivated", ct);
        audit.Record(AuditActions.StaffDeactivated, nameof(UserCompanyMembership), membership.Id, new { membership.UserId });
        await db.SaveChangesAsync(ct);
        return (await DescribeAsync([membership], ct))[0];
    }

    public async Task<Result<StaffResponse>> ReactivateAsync(Guid membershipId, CancellationToken ct)
    {
        if (await Members().FirstOrDefaultAsync(m => m.Id == membershipId, ct) is not { } membership) return NotFound;
        if (membership.IsActive) return (await DescribeAsync([membership], ct))[0];

        var role = await db.Set<Role>().FirstAsync(r => r.Id == membership.RoleId, ct);
        if (role.IsOwner && !(await ActorAsync(ct)).IsOwner) return StaffRules.OwnerOnly;
        if (await CheckUserLimitAsync(ct) is { } limit) return limit;

        membership.IsActive = true;
        audit.Record(AuditActions.StaffReactivated, nameof(UserCompanyMembership), membership.Id, new { membership.UserId });
        await db.SaveChangesAsync(ct);
        return (await DescribeAsync([membership], ct))[0];
    }

    /// <summary>Sets (or resets) a member's POS PIN; also clears a lockout. Self-service when membershipId is the caller's.</summary>
    public async Task<Result> SetPinAsync(Guid membershipId, SetPinRequest request, bool selfOnly, CancellationToken ct)
    {
        if (!PinPolicy.IsValidFormat(request.Pin)) return AuthService.PinInvalidFormat;
        if (await Members().FirstOrDefaultAsync(m => m.Id == membershipId, ct) is not { } membership) return NotFound;

        var actor = await ActorAsync(ct);
        if (selfOnly && membership.UserId != actor.UserId) return NotFound;
        var role = await db.Set<Role>().FirstAsync(r => r.Id == membership.RoleId, ct);
        if (role.IsOwner && !actor.IsOwner && membership.UserId != actor.UserId) return StaffRules.OwnerOnly;

        var user = await db.Set<User>().FirstAsync(u => u.Id == membership.UserId, ct);
        PinPolicy.Reset(membership, hasher.HashPassword(user, request.Pin));
        audit.Record(AuditActions.StaffPinChanged, nameof(UserCompanyMembership), membership.Id, new { membership.UserId });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Guid?> MyMembershipIdAsync(CancellationToken ct) =>
        await Members().Where(m => m.UserId == context.UserId).Select(m => (Guid?)m.Id).FirstOrDefaultAsync(ct);

    private IQueryable<UserCompanyMembership> Members() => db.Set<UserCompanyMembership>().Where(m => m.CompanyId == CompanyId);

    private async Task<Actor> ActorAsync(CancellationToken ct)
    {
        var row = await (from m in Members()
                         join r in db.Set<Role>() on m.RoleId equals r.Id
                         where m.UserId == context.UserId
                         select new { r.SystemRole }).FirstOrDefaultAsync(ct);
        return new Actor(context.UserId!.Value, row?.SystemRole == PosSaas.SharedKernel.Permissions.SystemRole.Owner,
            context.AllBranches, context.AllowedBranchIds);
    }

    private Task<int> ActiveOwnerCountAsync(CancellationToken ct) =>
        (from m in Members()
         join r in db.Set<Role>() on m.RoleId equals r.Id
         where m.IsActive && r.SystemRole == PosSaas.SharedKernel.Permissions.SystemRole.Owner
         select m.Id).CountAsync(ct);

    private async Task<Error?> CheckUserLimitAsync(CancellationToken ct)
    {
        var limits = await subscriptions.GetLimitsAsync(CompanyId, ct);
        if (limits is null) return null;
        var active = await Members().CountAsync(m => m.IsActive, ct);
        return active >= limits.MaxUsers ? LimitReached(limits.MaxUsers) : null;
    }

    private async Task<Error?> CheckBranchesAsync(IReadOnlyCollection<Guid> branchIds, CancellationToken ct)
    {
        if (branchIds.Count == 0) return null;
        var found = await db.Set<Branch>().CountAsync(b => branchIds.Contains(b.Id), ct);
        return found == branchIds.Count ? null : BranchNotFound;
    }

    private Task<List<UserBranchAccess>> AccessRowsAsync(Guid membershipId, CancellationToken ct) =>
        db.Set<UserBranchAccess>().Where(a => a.MembershipId == membershipId).ToListAsync(ct);

    private async Task<List<Guid>> BranchIdsOfAsync(Guid membershipId, CancellationToken ct) =>
        (await AccessRowsAsync(membershipId, ct)).Select(a => a.BranchId).ToList();

    /// <summary>Soft-deletes rows no longer wanted and adds the missing ones.</summary>
    private void ReplaceBranchAccess(Guid membershipId, IReadOnlyCollection<Guid> wanted, IReadOnlyCollection<UserBranchAccess> existing)
    {
        foreach (var row in existing.Where(a => !wanted.Contains(a.BranchId))) db.Remove(row);
        foreach (var branchId in wanted.Where(b => existing.All(a => a.BranchId != b)))
            db.Add(new UserBranchAccess { TenantId = CompanyId, MembershipId = membershipId, BranchId = branchId });
    }

    private async Task<List<StaffResponse>> DescribeAsync(IReadOnlyList<UserCompanyMembership> members, CancellationToken ct)
    {
        var userIds = members.Select(m => m.UserId).ToList();
        var memberIds = members.Select(m => m.Id).ToList();
        var users = await db.Set<User>().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, ct);
        var roles = await db.Set<Role>().ToDictionaryAsync(r => r.Id, ct);
        var access = (await db.Set<UserBranchAccess>().Where(a => memberIds.Contains(a.MembershipId)).ToListAsync(ct))
            .ToLookup(a => a.MembershipId, a => a.BranchId);
        var now = clock.GetUtcNow().UtcDateTime;

        return members
            .Select(m =>
            {
                // A user staged in this unit of work is not in the database yet.
                var user = users.GetValueOrDefault(m.UserId) ?? db.ChangeTracker.Entries<User>().First(e => e.Entity.Id == m.UserId).Entity;
                var role = roles[m.RoleId];
                return new StaffResponse(m.Id, user.Id, user.FullName, user.Email, user.Username, user.Phone, role.Id, role.Name,
                    role.IsOwner, m.AllBranches, access[m.Id].ToList(), m.IsActive, m.PinHash is not null, PinPolicy.IsLocked(m, now), m.JoinedAt);
            })
            .OrderByDescending(s => s.IsActive).ThenBy(s => s.FullName)
            .ToList();
    }

    [System.Text.RegularExpressions.GeneratedRegex("^[a-z0-9][a-z0-9._-]{2,31}$")]
    private static partial System.Text.RegularExpressions.Regex UsernamePattern();
}
