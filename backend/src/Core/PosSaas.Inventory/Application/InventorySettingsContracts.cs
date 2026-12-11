using PosSaas.Inventory.Domain;

namespace PosSaas.Inventory.Application;

/// <summary>Request to save company inventory settings at the expected revision.</summary>
public sealed record SaveInventorySettingsRequest(int Revision, InventorySettingsValues? Settings);

/// <summary>Company inventory settings and their persistence metadata.</summary>
public sealed record InventorySettingsResponse(
    int Revision,
    bool IsConfigured,
    DateTimeOffset? UpdatedAt,
    InventorySettingsValues Settings);

/// <summary>One saved revision in the company's inventory settings history.</summary>
public sealed record InventorySettingsAuditResponse(
    int Revision,
    string Action,
    Guid? ChangedByUserId,
    DateTimeOffset CreatedAt,
    InventorySettingsValues? Before,
    InventorySettingsValues After);
