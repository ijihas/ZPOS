using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Inventory.Domain;
using PosSaas.SharedKernel;
using Npgsql;

namespace PosSaas.Inventory.Application;

public sealed class InventorySettingsService(AppDbContext db, ITenantContext tenantContext) : IInventorySettingsService
{
    private static readonly JsonSerializerOptions StorageJsonOptions = CreateStorageJsonOptions();

    public async Task<InventorySettingsResponse> GetAsync(CancellationToken cancellationToken)
    {
        var entity = await db.Set<InventorySettings>().AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return entity is null
            ? new InventorySettingsResponse(0, false, null, InventorySettingsValues.Defaults)
            : ToResponse(entity);
    }

    public async Task<InventorySettingsResponse> SaveAsync(
        SaveInventorySettingsRequest request,
        CancellationToken cancellationToken)
    {
        var errors = InventorySettingsRules.Validate(request.Settings);
        if (errors.Count != 0)
            throw new InventorySettingsValidationException(errors);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var entity = await db.Set<InventorySettings>().SingleOrDefaultAsync(cancellationToken);
        var currentRevision = entity?.Revision ?? 0;
        if (request.Revision != currentRevision)
            throw new InventorySettingsConflictException("Inventory settings changed since they were loaded. Reload and retry.");

        var settings = request.Settings!;
        var before = entity is null ? null : Deserialize(entity.SettingsJson);
        if (before == settings && entity is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return ToResponse(entity);
        }

        var revision = currentRevision + 1;
        var afterJson = Serialize(settings);
        if (entity is null)
        {
            entity = new InventorySettings
            {
                SettingsJson = afterJson,
                Revision = revision,
                UpdatedByUserId = tenantContext.UserId,
            };
            db.Add(entity);
        }
        else
        {
            entity.SettingsJson = afterJson;
            entity.Revision = revision;
            entity.UpdatedByUserId = tenantContext.UserId;
        }

        db.Add(new InventorySettingsAudit
        {
            Revision = revision,
            Action = before is null ? "Created" : "Updated",
            ChangedByUserId = tenantContext.UserId,
            BeforeJson = before is null ? null : Serialize(before),
            AfterJson = afterJson,
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InventorySettingsConflictException("Inventory settings changed concurrently. Reload and retry.");
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new InventorySettingsConflictException("Inventory settings were saved concurrently. Reload and retry.");
        }

        return ToResponse(entity);
    }

    public async Task<IReadOnlyList<InventorySettingsAuditResponse>> GetAuditHistoryAsync(
        CancellationToken cancellationToken)
    {
        var history = await db.Set<InventorySettingsAudit>()
            .AsNoTracking()
            .OrderByDescending(item => item.Revision)
            .Take(100)
            .ToListAsync(cancellationToken);

        return history.Select(item => new InventorySettingsAuditResponse(
            item.Revision,
            item.Action,
            item.ChangedByUserId,
            new DateTimeOffset(DateTime.SpecifyKind(item.CreatedAt, DateTimeKind.Utc)),
            item.BeforeJson is null ? null : Deserialize(item.BeforeJson),
            Deserialize(item.AfterJson))).ToArray();
    }

    private static InventorySettingsResponse ToResponse(InventorySettings entity) =>
        new(entity.Revision, true,
            new DateTimeOffset(DateTime.SpecifyKind(entity.UpdatedAt ?? entity.CreatedAt, DateTimeKind.Utc)),
            Deserialize(entity.SettingsJson));

    private static string Serialize(InventorySettingsValues settings) =>
        JsonSerializer.Serialize(settings, StorageJsonOptions);

    private static InventorySettingsValues Deserialize(string json) =>
        JsonSerializer.Deserialize<InventorySettingsValues>(json, StorageJsonOptions)
        ?? throw new JsonException("Stored inventory settings were empty.");

    private static JsonSerializerOptions CreateStorageJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

public sealed class InventorySettingsValidationException(Dictionary<string, string[]> errors)
    : Exception("Inventory settings are invalid.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}

public sealed class InventorySettingsConflictException(string message) : Exception(message);
