namespace PosSaas.Inventory.Application;

public interface IInventorySettingsService
{
    Task<InventorySettingsResponse> GetAsync(CancellationToken cancellationToken);
    Task<InventorySettingsResponse> SaveAsync(SaveInventorySettingsRequest request, CancellationToken cancellationToken);
    Task<IReadOnlyList<InventorySettingsAuditResponse>> GetAuditHistoryAsync(CancellationToken cancellationToken);
}
