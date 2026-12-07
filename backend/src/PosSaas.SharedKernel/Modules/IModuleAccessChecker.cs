// Answers whether an installable application module is Active for the current company.
namespace PosSaas.SharedKernel.Modules;

public interface IModuleAccessChecker
{
    Task<bool> IsActiveAsync(string moduleKey, CancellationToken cancellationToken = default);
}
