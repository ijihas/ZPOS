// Links a user to a company with a role, branch scope and POS PIN; global so a user's companies can be listed.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class UserCompanyMembership : Entity
{
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid RoleId { get; set; }
    public bool IsActive { get; set; } = true;

    /// <summary>Head-office visibility: every branch, now and future. Otherwise see UserBranchAccess.</summary>
    public bool AllBranches { get; set; }

    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Hashed 4-digit POS PIN (spec 4.4); null when not set.</summary>
    public string? PinHash { get; set; }

    public int PinFailedAttempts { get; set; }
    public DateTime? PinLockedUntil { get; set; }
}

/// <summary>A branch a membership may access when AllBranches is false (TenantId = CompanyId).</summary>
public sealed class UserBranchAccess : BaseEntity
{
    public Guid MembershipId { get; set; }
    public Guid BranchId { get; set; }
}
