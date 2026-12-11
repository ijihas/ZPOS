// Roles of the selected company and their permissions (spec 4.3): Owner is locked; owner-only permissions stay with Owner.
using Microsoft.EntityFrameworkCore;
using PosSaas.Identity.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Identity.Application;

public sealed record RoleResponse(Guid Id, string Name, SystemRole? SystemRole, bool IsOwner, IReadOnlyList<string> Permissions, int MemberCount,
    decimal MaxDiscountPercent);

public sealed record PermissionResponse(string Key, string Group, bool OwnerOnly);

public sealed record UpdateRolePermissionsRequest(IReadOnlyList<string> Permissions);

public sealed record UpdateRoleDiscountRequest(decimal MaxDiscountPercent);

public sealed class RoleService(AppDbContext db, PermissionCatalog catalog, IAuditLog audit)
{
    public static readonly Error NotFound = Error.NotFound("role.not_found", "Role not found.");
    public static readonly Error OwnerLocked = Error.Conflict("role.owner_locked", "The Owner role always has every permission.");

    public static Error OwnerOnlyPermission(string key) => Error.Conflict(
        "role.permission_owner_only", $"'{key}' can only be held by the Owner.", new Dictionary<string, object?> { ["permission"] = key });

    public IReadOnlyList<PermissionResponse> Catalogue() =>
        catalog.All.Select(p => new PermissionResponse(p.Key, p.Group, p.OwnerOnly)).ToList();

    public async Task<List<RoleResponse>> ListAsync(CancellationToken ct)
    {
        var roles = await db.Set<Role>().ToListAsync(ct);
        var permissions = (await db.Set<RolePermission>().ToListAsync(ct)).ToLookup(p => p.RoleId, p => p.Permission);
        var members = await db.Set<UserCompanyMembership>()
            .Where(m => m.IsActive && roles.Select(r => r.Id).Contains(m.RoleId))
            .GroupBy(m => m.RoleId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        return roles
            .OrderBy(r => r.SystemRole ?? (SystemRole)int.MaxValue).ThenBy(r => r.Name)
            .Select(r => new RoleResponse(r.Id, r.Name, r.SystemRole, r.IsOwner, permissions[r.Id].Order().ToList(), members.GetValueOrDefault(r.Id),
                r.IsOwner ? 100m : r.MaxDiscountPercent))
            .ToList();
    }

    public async Task<Result<RoleResponse>> UpdatePermissionsAsync(Guid roleId, UpdateRolePermissionsRequest request, CancellationToken ct)
    {
        if (await db.Set<Role>().FirstOrDefaultAsync(r => r.Id == roleId, ct) is not { } role) return NotFound;
        if (role.IsOwner) return OwnerLocked;

        var wanted = (request.Permissions ?? []).Select(p => p.Trim()).Distinct().ToList();
        var unknown = wanted.Where(k => catalog.Find(k) is null).ToList();
        if (unknown.Count > 0)
            return Error.Validation(new Dictionary<string, string[]> { ["permissions"] = ["validation.unknown_permission"] }) with
            {
                Args = new Dictionary<string, object?> { ["unknown"] = unknown },
            };
        if (wanted.FirstOrDefault(k => catalog.Find(k)!.OwnerOnly) is { } ownerOnly) return OwnerOnlyPermission(ownerOnly);

        var existing = await db.Set<RolePermission>().Where(p => p.RoleId == roleId).ToListAsync(ct);
        var before = existing.Select(p => p.Permission).Order().ToList();
        foreach (var row in existing.Where(p => !wanted.Contains(p.Permission))) db.Remove(row);
        foreach (var key in wanted.Where(k => existing.All(p => p.Permission != k))) db.Add(new RolePermission { RoleId = roleId, Permission = key });

        audit.Record(AuditActions.RolePermissionsChanged, nameof(Role), role.Id, new { role = role.Name, before, after = wanted.Order() });
        await db.SaveChangesAsync(ct);
        return (await ListAsync(ct)).Single(r => r.Id == roleId);
    }

    /// <summary>Spec 5.6: the largest discount (percent) the role may give. The Owner's limit is fixed at 100.</summary>
    public async Task<Result<RoleResponse>> UpdateDiscountAsync(Guid roleId, UpdateRoleDiscountRequest request, CancellationToken ct)
    {
        if (await db.Set<Role>().FirstOrDefaultAsync(r => r.Id == roleId, ct) is not { } role) return NotFound;
        if (role.IsOwner) return OwnerLocked;
        if (request.MaxDiscountPercent is < 0 or > 100 || decimal.Round(request.MaxDiscountPercent, 2) != request.MaxDiscountPercent)
            return new ValidationErrors().Add("maxDiscountPercent", "validation.percent").ToError()!;

        var before = role.MaxDiscountPercent;
        role.MaxDiscountPercent = request.MaxDiscountPercent;
        audit.Record(AuditActions.RoleDiscountChanged, nameof(Role), role.Id, new { role = role.Name, before, after = role.MaxDiscountPercent });
        await db.SaveChangesAsync(ct);
        return (await ListAsync(ct)).Single(r => r.Id == roleId);
    }
}
