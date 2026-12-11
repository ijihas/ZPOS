using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Endpoints;

internal static class VoucherSeriesEndpoints
{
    public static IEndpointRouteBuilder MapVoucherSeriesEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var years = endpoints.MapGroup("/api/financial-years")
            .WithTags("Financial Years")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        years.MapGet("/", GetFinancialYears);
        years.MapPost("/", CreateFinancialYear);
        years.MapPut("/{id:guid}", UpdateFinancialYear);

        var branches = endpoints.MapGroup("/api/branches")
            .WithTags("Branches")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        branches.MapGet("/", GetBranches);
        branches.MapPost("/", CreateBranch);

        var series = endpoints.MapGroup("/api/voucher-series")
            .WithTags("Voucher Series")
            .RequireAuthorization(AuthPolicies.CompanySelected);
        series.MapGet("/", GetVoucherSeries);
        series.MapGet("/types", () => Results.Ok(VoucherTypes.All));
        series.MapPost("/", CreateVoucherSeries);
        series.MapPut("/{id:guid}", UpdateVoucherSeries);
        series.MapDelete("/{id:guid}", DeleteVoucherSeries);

        return endpoints;
    }

    private static async Task<IResult> GetFinancialYears(AppDbContext db, ITenantContext context, CancellationToken ct)
    {
        var years = await db.Set<FinancialYear>().AsNoTracking()
            .OrderByDescending(item => item.StartDate)
            .Select(item => new FinancialYearResponse(
                item.Id, item.Name, item.StartDate, item.EndDate, item.IsActive, item.IsDefault, item.IsClosed))
            .ToListAsync(ct);
        return Results.Ok(years);
    }

    private static async Task<IResult> CreateFinancialYear(
        FinancialYearRequest request,
        AppDbContext db,
        ITenantContext context,
        ClaimsPrincipal user,
        VoucherSeriesProvisioner provisioner,
        CancellationToken ct)
    {
        if (!CanManageFinancialYears(user)) return Results.Forbid();
        if (context.BranchId is not null) return Results.Forbid();
        var errors = FinancialYearRules.Validate(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        if (request.IsClosed)
            return Validation("isClosed", "Create the fiscal year first, then close it through the authorized close action.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await LockFinancialYearScope(db, context.TenantId, ct);
            var start = request.StartDate!.Value;
            var end = request.EndDate!.Value;
            var name = request.Name!.Trim();
            var existing = await db.Set<FinancialYear>()
                .FirstOrDefaultAsync(item => item.StartDate == start && item.EndDate == end, ct);
            if (existing is not null)
            {
                if (!string.Equals(existing.Name, name, StringComparison.OrdinalIgnoreCase)
                    || existing.IsActive != request.IsActive
                    || existing.IsDefault != request.IsDefault)
                    return Results.Conflict(new { message = "A fiscal year already exists for these dates with different settings." });

                await transaction.CommitAsync(ct);
                return Results.Ok(ToResponse(existing));
            }

            if (await HasOverlappingFinancialYear(db, start, end, null, ct))
                return Validation("dateRange", "Fiscal years cannot overlap.");

            var branches = await db.Set<Branch>().OrderBy(item => item.Name).ToListAsync(ct);
            if (branches.Count == 0)
                return Validation("branches", "Create a branch before creating a fiscal year.");

            var previousYear = await db.Set<FinancialYear>()
                .Where(item => item.EndDate < start)
                .OrderByDescending(item => item.EndDate)
                .FirstOrDefaultAsync(ct);
            if (request.IsDefault)
            {
                await ClearDefaultFinancialYear(db, null, ct);
                await db.SaveChangesAsync(ct);
            }

            var year = new FinancialYear
            {
                Name = name,
                StartDate = start,
                EndDate = end,
                IsActive = request.IsActive,
                IsDefault = request.IsDefault,
            };
            db.Add(year);
            await db.SaveChangesAsync(ct);
            await provisioner.ProvisionFinancialYearAsync(year, branches, previousYear, ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Created($"/api/financial-years/{year.Id}", ToResponse(year));
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { message = "A fiscal year conflicts with existing company data. Refresh and retry." });
        }
    }

    private static async Task<IResult> UpdateFinancialYear(
        Guid id,
        FinancialYearRequest request,
        AppDbContext db,
        ITenantContext context,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        if (!CanManageFinancialYears(user)) return Results.Forbid();
        if (context.BranchId is not null) return Results.Forbid();
        var errors = FinancialYearRules.Validate(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            await LockFinancialYearScope(db, context.TenantId, ct);
            var lockedId = await db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "tenancy"."financial_years"
                WHERE "Id" = {id}
                  AND "TenantId" = {context.TenantId}
                  AND "IsDeleted" = false
                FOR UPDATE
                """).SingleOrDefaultAsync(ct);
            if (lockedId == Guid.Empty) return Results.NotFound();

            var year = await db.Set<FinancialYear>().FirstOrDefaultAsync(item => item.Id == lockedId, ct);
            if (year is null) return Results.NotFound();
            if (year.IsClosed && !request.IsClosed)
                return Results.Conflict(new { message = "A closed fiscal year cannot be reopened from this screen." });
            if (request.IsClosed && !year.IsClosed && !CanCloseFinancialYear(user))
                return Results.Forbid();
            if (year.IsClosed && (year.Name != request.Name!.Trim()
                || year.StartDate != request.StartDate!.Value
                || year.EndDate != request.EndDate!.Value
                || year.IsActive != request.IsActive
                || year.IsDefault != request.IsDefault))
                return Results.Conflict(new { message = "A closed fiscal year is read-only." });

            var start = request.StartDate!.Value;
            var end = request.EndDate!.Value;
            if (await HasOverlappingFinancialYear(db, start, end, id, ct))
                return Validation("dateRange", "Fiscal years cannot overlap.");

            var datesChanged = start != year.StartDate || end != year.EndDate;
            if (datesChanged && await db.Set<VoucherNumberReservation>()
                .AnyAsync(item => item.FinancialYearId == id, ct))
                return Results.Conflict(new { message = "The date range cannot be changed after voucher numbers have been issued." });

            var willBeActive = request.IsActive && !request.IsClosed;
            var willBeDefault = request.IsDefault && willBeActive;
            if (willBeDefault && !year.IsDefault)
            {
                await ClearDefaultFinancialYear(db, id, ct);
                await db.SaveChangesAsync(ct);
            }

            year.Name = request.Name!.Trim();
            year.StartDate = start;
            year.EndDate = end;
            year.IsClosed = request.IsClosed;
            year.IsActive = willBeActive;
            year.IsDefault = willBeDefault;
            year.UpdatedByUserId = context.UserId;

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Ok(ToResponse(year));
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { message = "The fiscal year conflicts with existing company data. Refresh and retry." });
        }
    }

    private static async Task<IResult> GetBranches(AppDbContext db, ITenantContext context, CancellationToken ct)
    {
        var query = db.Set<Branch>().AsNoTracking();
        if (context.BranchId is { } branchId) query = query.Where(item => item.Id == branchId);
        var branches = await query.OrderByDescending(item => item.IsHeadOffice).ThenBy(item => item.Name)
            .Select(item => new VoucherBranchResponse(item.Id, item.Name, item.Code, item.IsHeadOffice))
            .ToListAsync(ct);
        return Results.Ok(branches);
    }

    private static async Task<IResult> CreateBranch(
        CreateBranchRequest request,
        AppDbContext db,
        ITenantContext context,
        ClaimsPrincipal user,
        VoucherSeriesProvisioner provisioner,
        CancellationToken ct)
    {
        if (!CanManageBranches(user)) return Results.Forbid();
        var name = request.Name?.Trim() ?? string.Empty;
        var code = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (name.Length is 0 or > 200) return Validation("name", "Branch name is required and must be 200 characters or fewer.");
        if (code.Length is 0 or > 32 || code.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
            return Validation("code", "Branch code is required and may contain only letters, numbers, and hyphens.");
        if (context.BranchId is not null) return Results.Forbid();
        if (await db.Set<Branch>().AnyAsync(item => item.Code == code, ct))
            return Results.Conflict(new { message = $"Branch code '{code}' is already in use." });

        var year = await db.Set<FinancialYear>()
            .Where(item => item.IsActive && !item.IsClosed)
            .OrderByDescending(item => item.IsDefault)
            .ThenByDescending(item => item.StartDate)
            .FirstOrDefaultAsync(ct);
        if (year is null)
            return Validation("financialYear", "Create or activate a financial year before adding a branch.");

        var sourceBranchId = await db.Set<Branch>()
            .Where(item => item.IsHeadOffice)
            .Select(item => (Guid?)item.Id)
            .FirstOrDefaultAsync(ct);
        var templates = sourceBranchId is null
            ? []
            : await db.Set<VoucherSeries>()
                .Where(item => item.BranchId == sourceBranchId && item.FinancialYearId == year.Id)
                .OrderBy(item => item.VoucherType)
                .ThenBy(item => item.SeriesName)
                .ToListAsync(ct);

        var branch = new Branch { Name = name, Code = code };
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.Add(branch);
            await db.SaveChangesAsync(ct);
            await provisioner.ProvisionBranchAsync(branch.Id, year.Id, templates, ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { message = "The branch code or generated series conflicts with existing company data." });
        }
        return Results.Created($"/api/branches/{branch.Id}", new VoucherBranchResponse(branch.Id, branch.Name, branch.Code, branch.IsHeadOffice));
    }

    private static async Task<IResult> GetVoucherSeries(
        AppDbContext db,
        ITenantContext context,
        Guid? financialYearId,
        string? voucherType,
        string? active,
        CancellationToken ct)
    {
        var query = from series in db.Set<VoucherSeries>().AsNoTracking()
                    join branch in db.Set<Branch>().AsNoTracking() on series.BranchId equals branch.Id
                    join year in db.Set<FinancialYear>().AsNoTracking() on series.FinancialYearId equals year.Id
                    select new { series, branch, year };

        if (context.BranchId is { } branchId) query = query.Where(item => item.series.BranchId == branchId);
        if (financialYearId is { } yearId) query = query.Where(item => item.series.FinancialYearId == yearId);
        if (!string.IsNullOrWhiteSpace(voucherType))
        {
            if (!Enum.TryParse<VoucherType>(voucherType, true, out var parsed) || !Enum.IsDefined(parsed))
                return Validation("voucherType", "Select a supported voucher type.");
            query = query.Where(item => item.series.VoucherType == parsed);
        }
        if (active is not null)
        {
            if (!bool.TryParse(active, out var isActive)) return Validation("active", "Active filter must be true or false.");
            query = query.Where(item => item.series.IsActive == isActive);
        }

        var rows = await query.OrderBy(item => item.branch.Name)
            .ThenBy(item => item.series.VoucherType)
            .ThenBy(item => item.series.SeriesName)
            .Select(item => new VoucherSeriesResponse(
                item.series.Id,
                item.series.BranchId,
                item.branch.Name,
                item.branch.Code,
                item.series.FinancialYearId,
                item.year.Name,
                item.series.VoucherType,
                VoucherTypes.All.Where(type => type.Type == item.series.VoucherType).Select(type => type.Name).First(),
                item.series.SeriesName,
                item.series.Prefix,
                item.series.Suffix,
                item.series.StartingNumber,
                item.series.CurrentNumber,
                Math.Max(item.series.StartingNumber, item.series.CurrentNumber + 1),
                item.series.NumberLength,
                item.series.IsDefault,
                item.series.AutoGenerateNumber,
                item.series.IsActive))
            .ToListAsync(ct);

        return Results.Ok(rows);
    }

    private static async Task<IResult> CreateVoucherSeries(
        VoucherSeriesRequest request,
        AppDbContext db,
        ITenantContext context,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        if (!CanManageSeries(user)) return Results.Forbid();
        var errors = ValidateSeries(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        if (!await IsValidBranchAndYear(db, context, request.BranchId, request.FinancialYearId, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["branchId"] = ["Branch or financial year is not available in the selected company and branch scope."] });
        if (await db.Set<VoucherSeries>().AnyAsync(item =>
                item.BranchId == request.BranchId && item.FinancialYearId == request.FinancialYearId
                && item.VoucherType == request.VoucherType && item.SeriesName.ToLower() == request.SeriesName.Trim().ToLower(), ct))
            return Results.Conflict(new { message = "A series with this name already exists for the selected branch, financial year, and voucher type." });

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (request.IsDefault)
        {
            await ClearDefaultSeries(db, request, null, ct);
            await db.SaveChangesAsync(ct);
        }
        var series = FromRequest(request);
        db.Add(series);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { message = "The series conflicts with an existing series or default selection. Refresh and retry." });
        }

        return Results.Created($"/api/voucher-series/{series.Id}", series.Id);
    }

    private static async Task<IResult> UpdateVoucherSeries(
        Guid id,
        VoucherSeriesRequest request,
        AppDbContext db,
        ITenantContext context,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        if (!CanManageSeries(user)) return Results.Forbid();
        var errors = ValidateSeries(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var lockedId = await LockVoucherSeries(db, id, context, ct);
        if (lockedId == Guid.Empty) return Results.NotFound();
        var series = await db.Set<VoucherSeries>().FirstOrDefaultAsync(item => item.Id == id, ct);
        if (series is null) return Results.NotFound();
        if (context.BranchId is { } scopedBranch && series.BranchId != scopedBranch)
            return Results.NotFound();
        if (!await IsValidBranchAndYear(db, context, request.BranchId, request.FinancialYearId, ct))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["branchId"] = ["Branch or financial year is not available in the selected company and branch scope."] });
        if (await db.Set<VoucherSeries>().AnyAsync(item =>
                item.Id != id && item.BranchId == request.BranchId && item.FinancialYearId == request.FinancialYearId
                && item.VoucherType == request.VoucherType && item.SeriesName.ToLower() == request.SeriesName.Trim().ToLower(), ct))
            return Results.Conflict(new { message = "A series with this name already exists for the selected branch, financial year, and voucher type." });

        var hasNumbers = await db.Set<VoucherNumberReservation>().AnyAsync(item => item.VoucherSeriesId == id, ct);
        if (hasNumbers && (!request.IsActive
            || request.BranchId != series.BranchId
            || request.FinancialYearId != series.FinancialYearId
            || request.VoucherType != series.VoucherType
            || !string.Equals(request.Prefix.Trim(), series.Prefix, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(request.Suffix?.Trim(), series.Suffix, StringComparison.OrdinalIgnoreCase)
            || request.StartingNumber != series.StartingNumber
            || request.NumberLength != series.NumberLength))
            return Results.Conflict(new { message = "This series has issued numbers; its numbering scope and format cannot be changed or deactivated." });

        if (request.IsDefault)
        {
            await ClearDefaultSeries(db, request, id, ct);
            await db.SaveChangesAsync(ct);
        }
        ApplyRequest(series, request);
        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { message = "The series conflicts with an existing series or default selection. Refresh and retry." });
        }

        return Results.Ok(series.Id);
    }

    private static async Task<IResult> DeleteVoucherSeries(
        Guid id,
        AppDbContext db,
        ITenantContext context,
        ClaimsPrincipal user,
        CancellationToken ct)
    {
        if (!CanManageSeries(user)) return Results.Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var lockedId = await LockVoucherSeries(db, id, context, ct);
        if (lockedId == Guid.Empty) return Results.NotFound();
        var series = await db.Set<VoucherSeries>().FirstOrDefaultAsync(item => item.Id == id, ct);
        if (series is null) return Results.NotFound();
        if (context.BranchId is { } scopedBranch && series.BranchId != scopedBranch)
            return Results.NotFound();
        if (await db.Set<VoucherNumberReservation>().AnyAsync(item => item.VoucherSeriesId == id, ct))
            return Results.Conflict(new { message = "This series has issued numbers and cannot be deleted. Deactivate it instead." });
        db.Remove(series);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Results.NoContent();
    }

    private static Task<Guid> LockVoucherSeries(
        AppDbContext db,
        Guid id,
        ITenantContext context,
        CancellationToken ct) =>
        db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value"
            FROM "tenancy"."voucher_series"
            WHERE "Id" = {id}
              AND "TenantId" = {context.TenantId}
              AND "IsDeleted" = false
              AND ({context.BranchId} IS NULL OR "BranchId" = {context.BranchId})
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);

    private static async Task<bool> IsValidBranchAndYear(
        AppDbContext db, ITenantContext context, Guid branchId, Guid financialYearId, CancellationToken ct)
    {
        if (context.BranchId is { } selectedBranch && selectedBranch != branchId) return false;
        var branchExists = await db.Set<Branch>().AnyAsync(item => item.Id == branchId, ct);
        var yearExists = await db.Set<FinancialYear>().AnyAsync(item => item.Id == financialYearId && !item.IsClosed, ct);
        return branchExists && yearExists;
    }

    private static async Task LockFinancialYearScope(AppDbContext db, Guid tenantId, CancellationToken ct)
    {
        var lockedCompanyId = await db.Database.SqlQuery<Guid>($"""
            SELECT "Id" AS "Value"
            FROM "tenancy"."companies"
            WHERE "Id" = {tenantId}
            FOR UPDATE
            """).SingleOrDefaultAsync(ct);
        if (lockedCompanyId != tenantId)
            throw new InvalidOperationException("The selected company no longer exists.");
    }

    private static async Task ClearDefaultFinancialYear(
        AppDbContext db,
        Guid? exceptId,
        CancellationToken ct)
    {
        var defaults = await db.Set<FinancialYear>()
            .Where(item => item.IsDefault && (exceptId == null || item.Id != exceptId))
            .ToListAsync(ct);
        foreach (var item in defaults) item.IsDefault = false;
    }

    private static async Task<bool> HasOverlappingFinancialYear(
        AppDbContext db,
        DateOnly start,
        DateOnly end,
        Guid? exceptId,
        CancellationToken ct)
    {
        var existingYears = await db.Set<FinancialYear>().AsNoTracking()
            .Where(item => exceptId == null || item.Id != exceptId)
            .ToListAsync(ct);
        return existingYears.Any(item =>
            FinancialYearRules.Overlaps(start, end, item.StartDate, item.EndDate));
    }

    private static async Task ClearDefaultSeries(
        AppDbContext db, VoucherSeriesRequest request, Guid? exceptId, CancellationToken ct)
    {
        var current = await db.Set<VoucherSeries>()
            .Where(item => item.BranchId == request.BranchId && item.FinancialYearId == request.FinancialYearId
                && item.VoucherType == request.VoucherType && item.IsDefault && item.IsActive
                && (exceptId == null || item.Id != exceptId))
            .ToListAsync(ct);
        foreach (var item in current) item.IsDefault = false;
    }

    private static VoucherSeries FromRequest(VoucherSeriesRequest request)
    {
        var series = new VoucherSeries();
        ApplyRequest(series, request);
        return series;
    }

    private static void ApplyRequest(VoucherSeries series, VoucherSeriesRequest request)
    {
        series.BranchId = request.BranchId;
        series.FinancialYearId = request.FinancialYearId;
        series.VoucherType = request.VoucherType;
        series.SeriesName = request.SeriesName.Trim();
        series.Prefix = request.Prefix.Trim().ToUpperInvariant();
        series.Suffix = string.IsNullOrWhiteSpace(request.Suffix) ? null : request.Suffix.Trim().ToUpperInvariant();
        series.StartingNumber = request.StartingNumber;
        series.NumberLength = request.NumberLength;
        series.IsDefault = request.IsDefault;
        series.AutoGenerateNumber = request.AutoGenerateNumber;
        series.IsActive = request.IsActive;
    }

    private static Dictionary<string, string[]> ValidateSeries(VoucherSeriesRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.BranchId == Guid.Empty) errors["branchId"] = ["Branch is required."];
        if (request.FinancialYearId == Guid.Empty) errors["financialYearId"] = ["Financial year is required."];
        if (!Enum.IsDefined(request.VoucherType)) errors["voucherType"] = ["Select a supported voucher type."];
        if (string.IsNullOrWhiteSpace(request.SeriesName) || request.SeriesName.Trim().Length > 100)
            errors["seriesName"] = ["Series name is required and must be 100 characters or fewer."];
        if (!IsValidCode(request.Prefix, 24))
            errors["prefix"] = ["Prefix is required and may contain only letters, numbers, and hyphens (up to 24 characters)."];
        if (!string.IsNullOrWhiteSpace(request.Suffix) && !IsValidCode(request.Suffix, 24))
            errors["suffix"] = ["Suffix may contain only letters, numbers, and hyphens (up to 24 characters)."];
        if (request.StartingNumber < 1 || request.StartingNumber > 9_000_000_000_000_000)
            errors["startingNumber"] = ["Starting number must be between 1 and 9,000,000,000,000,000."];
        if (request.NumberLength is < 1 or > 18)
            errors["numberLength"] = ["Number length must be between 1 and 18."];
        if (request.IsDefault && !request.IsActive)
            errors["isDefault"] = ["An inactive series cannot be the default series."];
        return errors;
    }

    private static bool IsValidCode(string? value, int maxLength) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Trim().Length <= maxLength
        && value.Trim().All(character => char.IsAsciiLetterOrDigit(character) || character == '-');

    private static bool CanManageSeries(ClaimsPrincipal user) =>
        HasPermission(user, TenancyPermissions.VoucherSeriesManage, TenancyPermissions.SettingsManage);

    private static bool CanManageFinancialYears(ClaimsPrincipal user) =>
        HasPermission(user, TenancyPermissions.FinancialYearManage, TenancyPermissions.VoucherSeriesManage, TenancyPermissions.SettingsManage);

    private static bool CanCloseFinancialYear(ClaimsPrincipal user) =>
        HasPermission(user, TenancyPermissions.FinancialYearClose, TenancyPermissions.SettingsManage);

    private static bool CanManageBranches(ClaimsPrincipal user) =>
        HasPermission(user, TenancyPermissions.BranchManage, TenancyPermissions.VoucherSeriesManage);

    private static bool HasPermission(ClaimsPrincipal user, params string[] permissions) =>
        user.HasClaim(PermissionAttribute.ClaimType, "*")
        || permissions.Any(permission => user.HasClaim(PermissionAttribute.ClaimType, permission));

    private static FinancialYearResponse ToResponse(FinancialYear year) =>
        new(year.Id, year.Name, year.StartDate, year.EndDate, year.IsActive, year.IsDefault, year.IsClosed);

    private static IResult Validation(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}

public sealed record CreateBranchRequest(string? Name, string? Code);
