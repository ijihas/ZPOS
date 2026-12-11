// The signed-in user and selected company (tenant) / branch for the current request or job.
namespace PosSaas.SharedKernel;

public interface ITenantContext
{
    /// <summary>The selected company's Id; Guid.Empty when no company is selected.</summary>
    Guid TenantId { get; }

    /// <summary>The branch the token was issued for (the device's branch), if any.</summary>
    Guid? BranchId { get; }

    Guid? UserId { get; }

    /// <summary>Head-office visibility: the membership covers every branch of the company.</summary>
    bool AllBranches { get; }

    /// <summary>Branches the membership may access when <see cref="AllBranches"/> is false.</summary>
    IReadOnlyCollection<Guid> AllowedBranchIds { get; }

    bool HasCompany => TenantId != Guid.Empty;

    /// <summary>Branch access check used by every branch-scoped query and command.</summary>
    bool CanAccessBranch(Guid branchId) => AllBranches || AllowedBranchIds.Contains(branchId);
}
