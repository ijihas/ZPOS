// Scoped, mutable ITenantContext populated by the API's tenant resolution middleware.
using PosSaas.SharedKernel;

namespace PosSaas.Infrastructure.Tenancy;

public sealed class TenantContext : ITenantContext
{
    public Guid TenantId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? UserId { get; private set; }

    public void SetUser(Guid userId) => UserId = userId;

    public void SetCompany(Guid companyId, Guid? branchId)
    {
        TenantId = companyId;
        BranchId = branchId;
    }
}
