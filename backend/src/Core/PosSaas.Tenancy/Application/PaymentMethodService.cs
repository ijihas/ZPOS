// Payment methods per company (spec 5.5): the standard ones are created with the company; owners can rename,
// reorder, switch off or add methods. Cash and Credit (on account) are built in and can only be switched off.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record PaymentMethodResponse(Guid Id, PaymentMethodKind Kind, string Name, bool IsActive, bool AsksForReference, int SortOrder, bool IsBuiltIn);

public sealed record SavePaymentMethodRequest(PaymentMethodKind Kind, string Name, bool IsActive = true, bool AsksForReference = false, int? SortOrder = null);

public sealed class PaymentMethodService(AppDbContext db, IAuditLog audit)
{
    public static readonly Error NotFound = Error.NotFound("payment_method.not_found", "Payment method not found.");
    public static readonly Error NameTaken = Error.Conflict("payment_method.name_taken", "Another payment method already has this name.");
    public static readonly Error BuiltIn = Error.Conflict("payment_method.built_in", "Cash and Credit are built in: switch them off instead of deleting.");
    public static readonly Error LastActive = Error.Conflict("payment_method.last_active", "At least one payment method must stay active.");

    /// <summary>Built-in kinds: exactly one each, never deleted, kind fixed.</summary>
    public static bool IsBuiltInKind(PaymentMethodKind kind) => kind is PaymentMethodKind.Cash or PaymentMethodKind.Credit;

    /// <summary>All methods (activeOnly for the payment screen), in their sort order.</summary>
    public async Task<List<PaymentMethodResponse>> ListAsync(bool activeOnly, CancellationToken ct) =>
        (await db.Set<PaymentMethod>().Where(m => !activeOnly || m.IsActive).OrderBy(m => m.SortOrder).ThenBy(m => m.Name).ToListAsync(ct))
        .Select(ToResponse).ToList();

    public async Task<Result<PaymentMethodResponse>> CreateAsync(SavePaymentMethodRequest request, CancellationToken ct)
    {
        if (Validate(request) is { } invalid) return invalid;
        if (IsBuiltInKind(request.Kind)) return new ValidationErrors().Add("kind", "validation.invalid_value").ToError()!;
        var name = request.Name.Trim();
        if (await NameUsedAsync(name, null, ct)) return NameTaken;

        var method = new PaymentMethod
        {
            Kind = request.Kind,
            Name = name,
            IsActive = request.IsActive,
            AsksForReference = request.AsksForReference,
            SortOrder = request.SortOrder ?? (await db.Set<PaymentMethod>().MaxAsync(m => (int?)m.SortOrder, ct) ?? -1) + 1,
        };
        db.Add(method);
        audit.Record(AuditActions.PaymentMethodCreated, nameof(PaymentMethod), method.Id, new { method.Kind, method.Name });
        await db.SaveChangesAsync(ct);
        return ToResponse(method);
    }

    public async Task<Result<PaymentMethodResponse>> UpdateAsync(Guid id, SavePaymentMethodRequest request, CancellationToken ct)
    {
        if (Validate(request) is { } invalid) return invalid;
        if (await db.Set<PaymentMethod>().FirstOrDefaultAsync(m => m.Id == id, ct) is not { } method) return NotFound;
        // A built-in method keeps its kind, and no other method can become Cash or Credit.
        if (request.Kind != method.Kind && (IsBuiltInKind(method.Kind) || IsBuiltInKind(request.Kind)))
            return new ValidationErrors().Add("kind", "validation.invalid_value").ToError()!;
        var name = request.Name.Trim();
        if (await NameUsedAsync(name, id, ct)) return NameTaken;
        if (method.IsActive && !request.IsActive && !await db.Set<PaymentMethod>().AnyAsync(m => m.Id != id && m.IsActive, ct)) return LastActive;

        method.Kind = request.Kind;
        method.Name = name;
        method.IsActive = request.IsActive;
        method.AsksForReference = request.AsksForReference;
        method.SortOrder = request.SortOrder ?? method.SortOrder;
        audit.Record(AuditActions.PaymentMethodUpdated, nameof(PaymentMethod), method.Id, new { method.Kind, method.Name, method.IsActive });
        await db.SaveChangesAsync(ct);
        return ToResponse(method);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await db.Set<PaymentMethod>().FirstOrDefaultAsync(m => m.Id == id, ct) is not { } method) return NotFound;
        if (IsBuiltInKind(method.Kind)) return BuiltIn;
        if (method.IsActive && !await db.Set<PaymentMethod>().AnyAsync(m => m.Id != id && m.IsActive, ct)) return LastActive;

        db.Remove(method); // soft delete
        audit.Record(AuditActions.PaymentMethodDeleted, nameof(PaymentMethod), method.Id, new { method.Kind, method.Name });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private Task<bool> NameUsedAsync(string name, Guid? except, CancellationToken ct) =>
        db.Set<PaymentMethod>().AnyAsync(m => m.Name.ToLower() == name.ToLower() && m.Id != except, ct);

    private static Error? Validate(SavePaymentMethodRequest r) => new ValidationErrors()
        .AddIf(string.IsNullOrWhiteSpace(r.Name), "name", "validation.required")
        .AddIf(r.Name?.Trim().Length > 64, "name", "validation.too_long")
        .AddIf(!Enum.IsDefined(r.Kind), "kind", "validation.invalid_value")
        .AddIf(r.SortOrder is < 0 or > 999, "sortOrder", "validation.invalid_value")
        .ToError();

    private static PaymentMethodResponse ToResponse(PaymentMethod m) =>
        new(m.Id, m.Kind, m.Name, m.IsActive, m.AsksForReference, m.SortOrder, IsBuiltInKind(m.Kind));
}
