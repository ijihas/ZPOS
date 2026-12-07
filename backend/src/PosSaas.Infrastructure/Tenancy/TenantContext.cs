// Scoped, mutable ITenantContext populated by the API's tenant resolution middleware.
using PosSaas.SharedKernel;

namespace PosSaas.Infrastructure.Tenancy;

public sealed class TenantContext : ITenantContext
{
    public Guid TenantId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? UserId { get; private set; }
    public bool AllBranches { get; private set; }
    public IReadOnlyCollection<Guid> AllowedBranchIds { get; private set; } = [];

    public void SetUser(Guid userId) => UserId = userId;

    /// <summary>Selects a company. Without explicit access lists (jobs, tests) the context sees every branch.</summary>
    public void SetCompany(Guid companyId, Guid? branchId, bool allBranches = true, IReadOnlyCollection<Guid>? allowedBranchIds = null)
    {
        TenantId = companyId;
        BranchId = branchId;
        AllBranches = allBranches;
        AllowedBranchIds = allowedBranchIds ?? [];
    }
}
