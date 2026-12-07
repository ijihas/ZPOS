// Ports implemented by ModuleRegistry: active applications per company, and staging an app for a new company.
namespace PosSaas.Tenancy.Application;

public interface ICompanyAppStats
{
    /// <summary>Keys of the Active applications of each company (companies with none are absent).</summary>
    Task<IReadOnlyDictionary<Guid, string[]>> GetActiveModuleKeysAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);
}

public interface ICompanyModuleActivator
{
    /// <summary>Stages the application as Active for a company being created; the caller saves the unit of work.</summary>
    void StageActivation(Guid companyId, string moduleKey);
}
