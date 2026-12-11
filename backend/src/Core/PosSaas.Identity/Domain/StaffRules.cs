// Who may change whose membership (spec 4.3): Owner protections and branch-scope limits for non-head-office managers.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

/// <summary>The acting user's position in the company.</summary>
public sealed record Actor(Guid UserId, bool IsOwner, bool AllBranches, IReadOnlyCollection<Guid> BranchIds);

public static class StaffRules
{
    public static readonly Error OwnerOnly = Error.Forbidden("staff.owner_only", "Only an Owner can assign or change the Owner role.");
    public static readonly Error LastOwner = Error.Conflict("staff.last_owner", "The company must keep at least one active Owner.");
    public static readonly Error NotSelf = Error.Conflict("staff.not_self", "You cannot deactivate yourself.");
    public static readonly Error BranchScope = Error.Forbidden("staff.branch_scope", "You can only give access to branches you can access.");

    /// <summary>Checks a role/branch assignment (create or update) by the actor.</summary>
    public static Result CanAssign(Actor actor, bool targetIsOwner, bool newRoleIsOwner, bool allBranches, IReadOnlyCollection<Guid> branchIds)
    {
        if ((targetIsOwner || newRoleIsOwner) && !actor.IsOwner) return OwnerOnly;
        if (!actor.AllBranches && (allBranches || branchIds.Any(b => !actor.BranchIds.Contains(b)))) return BranchScope;
        return Result.Success();
    }

    /// <summary>Checks removing Owner rights (demotion or deactivation) from the target.</summary>
    public static Result CanRemoveOwner(int activeOwnerCount) => activeOwnerCount <= 1 ? LastOwner : Result.Success();

    public static Result CanDeactivate(Actor actor, Guid targetUserId, bool targetIsOwner)
    {
        if (actor.UserId == targetUserId) return NotSelf;
        if (targetIsOwner && !actor.IsOwner) return OwnerOnly;
        return Result.Success();
    }
}
