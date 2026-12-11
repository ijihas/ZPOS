namespace PosSaas.Taxes.Application;

public interface ITaxMasterService
{
    Task<IReadOnlyList<TaxMasterResponse>> GetAllAsync(DateOnly? asOf, bool includeInactive, CancellationToken ct);
    Task<TaxMasterResponse?> GetByIdAsync(Guid id, DateOnly? asOf, CancellationToken ct);
    Task<IReadOnlyList<TaxRateVersionResponse>?> GetVersionsAsync(Guid id, CancellationToken ct);
    Task<TaxMasterResponse> CreateAsync(CreateTaxMasterRequest request, CancellationToken ct);
    Task<TaxMasterResponse?> UpdateAsync(Guid id, UpdateTaxMasterRequest request, CancellationToken ct);
    Task<IReadOnlyList<TaxCategoryResponse>> GetCategoriesAsync(bool includeInactive, CancellationToken ct);
    Task<TaxCategoryResponse> CreateCategoryAsync(CreateTaxCategoryRequest request, CancellationToken ct);
    Task<TaxCategoryResponse?> UpdateCategoryAsync(Guid id, UpdateTaxCategoryRequest request, CancellationToken ct);
    Task<TaxCalculationResponse?> CalculateAsync(CalculateTaxRequest request, CancellationToken ct);
}

public sealed class TaxMasterConflictException(string message) : Exception(message);

public sealed class TaxMasterValidationException(string message) : Exception(message);
