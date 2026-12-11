// Branch management for the selected company (spec 4.2): plan MaxBranches, unique codes, exactly one head office.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record BranchResponse(Guid Id, string Name, string Code, string? Address, string? Phone, bool IsHeadOffice, BranchStatus Status);

public sealed record SaveBranchRequest(string Name, string? Code = null, string? Address = null, string? Phone = null, BranchStatus? Status = null);

public sealed class BranchService(
    AppDbContext db, ITenantContext context, ICompanySubscriptions subscriptions, IAuditLog audit, VoucherSeriesProvisioner voucherSeries)
{
    public static readonly Error NotFound = Error.NotFound("branch.not_found", "Branch not found.");
    public static readonly Error CodeTaken = Error.Conflict("branch.code_taken", "Another branch already uses this code.");
    public static readonly Error HeadOfficeCannotBeDeleted =
        Error.Conflict("branch.head_office_delete", "The head office cannot be deleted. Make another branch the head office first.");
    public static readonly Error HeadOfficeMustBeActive =
        Error.Conflict("branch.head_office_inactive", "The head office must be active.");

    public static Error LimitReached(int max) =>
        Error.Conflict("plan.branch_limit", $"Your plan allows {max} branches.", new Dictionary<string, object?> { ["max"] = max });

    /// <summary>Branches the caller can access (all of them for head-office users).</summary>
    public async Task<List<BranchResponse>> ListAsync(CancellationToken ct)
    {
        var branches = await db.Set<Branch>().OrderByDescending(b => b.IsHeadOffice).ThenBy(b => b.Code).ToListAsync(ct);
        return branches.Where(b => context.CanAccessBranch(b.Id)).Select(ToResponse).ToList();
    }

    public async Task<Result<BranchResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await FindAccessibleAsync(id, ct) is { } branch ? ToResponse(branch) : NotFound;

    public async Task<Result<BranchResponse>> CreateAsync(SaveBranchRequest request, CancellationToken ct)
    {
        if (Validate(request) is { } invalid) return invalid;

        var limits = await subscriptions.GetLimitsAsync(context.TenantId, ct);
        var count = await db.Set<Branch>().CountAsync(ct);
        if (limits is not null && count >= limits.MaxBranches) return LimitReached(limits.MaxBranches);

        var codes = await db.Set<Branch>().IgnoreQueryFilters().Where(b => b.TenantId == context.TenantId).Select(b => b.Code).ToListAsync(ct);
        var code = string.IsNullOrWhiteSpace(request.Code) ? CompanyCodes.NextBranchCode(codes) : request.Code.Trim().ToUpperInvariant();
        if (await db.Set<Branch>().AnyAsync(b => b.Code == code, ct)) return CodeTaken;

        var branch = new Branch
        {
            Name = request.Name.Trim(),
            Code = code,
            Address = request.Address?.Trim(),
            Phone = request.Phone?.Trim(),
            Status = request.Status ?? BranchStatus.Active,
        };
        db.Add(branch);
        // Voucher series for every open financial year, copied from the head office's (else the defaults).
        var headOfficeId = await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
        foreach (var yearId in await db.Set<FinancialYear>().Where(y => !y.IsClosed).Select(y => y.Id).ToListAsync(ct))
        {
            var templates = headOfficeId is { } ho
                ? await db.Set<VoucherSeries>().Where(s => s.BranchId == ho && s.FinancialYearId == yearId).ToListAsync(ct)
                : [];
            await voucherSeries.ProvisionBranchAsync(branch.Id, yearId, templates, ct);
        }
        audit.Record(AuditActions.BranchCreated, nameof(Branch), branch.Id, new { branch.Name, branch.Code });
        await db.SaveChangesAsync(ct);
        return ToResponse(branch);
    }

    public async Task<Result<BranchResponse>> UpdateAsync(Guid id, SaveBranchRequest request, CancellationToken ct)
    {
        if (Validate(request) is { } invalid) return invalid;
        if (await FindAccessibleAsync(id, ct) is not { } branch) return NotFound;

        var code = string.IsNullOrWhiteSpace(request.Code) ? branch.Code : request.Code.Trim().ToUpperInvariant();
        if (code != branch.Code && await db.Set<Branch>().AnyAsync(b => b.Code == code && b.Id != id, ct)) return CodeTaken;
        var status = request.Status ?? branch.Status;
        if (branch.IsHeadOffice && status != BranchStatus.Active) return HeadOfficeMustBeActive;

        branch.Name = request.Name.Trim();
        branch.Code = code;
        branch.Address = request.Address?.Trim();
        branch.Phone = request.Phone?.Trim();
        branch.Status = status;
        audit.Record(AuditActions.BranchUpdated, nameof(Branch), branch.Id, new { branch.Name, branch.Code, branch.Status });
        await db.SaveChangesAsync(ct);
        return ToResponse(branch);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await FindAccessibleAsync(id, ct) is not { } branch) return NotFound;
        if (branch.IsHeadOffice) return HeadOfficeCannotBeDeleted;

        db.Remove(branch); // soft delete (BaseEntity)
        audit.Record(AuditActions.BranchDeleted, nameof(Branch), branch.Id, new { branch.Name, branch.Code });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    /// <summary>Moves the head-office flag; two saves in one transaction keep the single-head-office index valid.</summary>
    public async Task<Result<BranchResponse>> SetHeadOfficeAsync(Guid id, CancellationToken ct)
    {
        if (await FindAccessibleAsync(id, ct) is not { } branch) return NotFound;
        if (branch.IsHeadOffice) return ToResponse(branch);
        if (branch.Status != BranchStatus.Active) return HeadOfficeMustBeActive;

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var current = await db.Set<Branch>().Where(b => b.IsHeadOffice).ToListAsync(ct);
        current.ForEach(b => b.IsHeadOffice = false);
        await db.SaveChangesAsync(ct);

        branch.IsHeadOffice = true;
        audit.Record(AuditActions.HeadOfficeChanged, nameof(Branch), branch.Id, new { from = current.Select(b => b.Id), to = branch.Id });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToResponse(branch);
    }

    private async Task<Branch?> FindAccessibleAsync(Guid id, CancellationToken ct) =>
        context.CanAccessBranch(id) ? await db.Set<Branch>().FirstOrDefaultAsync(b => b.Id == id, ct) : null;

    private static Error? Validate(SaveBranchRequest request) => new ValidationErrors()
        .AddIf(string.IsNullOrWhiteSpace(request.Name), "name", "validation.required")
        .AddIf(request.Name?.Trim().Length > 200, "name", "validation.too_long")
        .AddIf(request.Code is { } c && !string.IsNullOrWhiteSpace(c) && (c.Trim().Length > 16 || !c.Trim().All(char.IsAsciiLetterOrDigit)),
            "code", "validation.invalid_value")
        .AddIf(request.Address?.Length > 500, "address", "validation.too_long")
        .AddIf(request.Phone?.Trim().Length > 32, "phone", "validation.too_long")
        .ToError();

    private static BranchResponse ToResponse(Branch b) => new(b.Id, b.Name, b.Code, b.Address, b.Phone, b.IsHeadOffice, b.Status);
}
