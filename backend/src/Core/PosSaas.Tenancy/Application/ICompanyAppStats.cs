// Port implemented by ModuleRegistry: how many applications each company has Active.
namespace PosSaas.Tenancy.Application;

public interface ICompanyAppStats
{
    Task<IReadOnlyDictionary<Guid, int>> CountActiveAppsAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);
}
