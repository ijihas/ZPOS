// Port implemented by Identity: who belongs to which company (keeps Tenancy free of an Identity reference).
namespace PosSaas.Tenancy.Application;

public sealed record CompanyMembershipInfo(Guid CompanyId, string RoleName);

public interface ICompanyMembershipDirectory
{
    /// <summary>Active memberships of the user.</summary>
    Task<IReadOnlyList<CompanyMembershipInfo>> GetActiveMembershipsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountActiveUsersAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);

    /// <summary>Distinct active users across all active memberships of the platform (admin stats).</summary>
    Task<int> CountActiveUsersOnPlatformAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages the system roles (Owner, Manager, Cashier, Waiter, Staff) with default permissions and an Owner
    /// membership covering all branches; the caller saves the unit of work.
    /// </summary>
    void StageCompanyAccess(Guid companyId, Guid ownerUserId);
}
