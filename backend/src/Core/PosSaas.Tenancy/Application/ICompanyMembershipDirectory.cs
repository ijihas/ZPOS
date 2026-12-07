// Port implemented by Identity: who belongs to which company (keeps Tenancy free of an Identity reference).
namespace PosSaas.Tenancy.Application;

public sealed record CompanyMembershipInfo(Guid CompanyId, string RoleName);

public interface ICompanyMembershipDirectory
{
    /// <summary>Active memberships of the user.</summary>
    Task<IReadOnlyList<CompanyMembershipInfo>> GetActiveMembershipsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountActiveUsersAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);

    /// <summary>Stages an Owner role and membership for a new company; the caller saves the unit of work.</summary>
    void AddOwner(Guid companyId, Guid userId);
}
