// The signed-in user and selected company (tenant) / branch for the current request or job.
namespace PosSaas.SharedKernel;

public interface ITenantContext
{
    /// <summary>The selected company's Id; Guid.Empty when no company is selected.</summary>
    Guid TenantId { get; }
    Guid? BranchId { get; }
    Guid? UserId { get; }

    bool HasCompany => TenantId != Guid.Empty;
}
