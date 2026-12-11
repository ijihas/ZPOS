using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed class VoucherNumberAllocator(AppDbContext db, ITenantContext tenantContext) : IVoucherNumberAllocator
{
    public async Task<VoucherNumberAllocation> AllocateAsync(
        Guid branchId,
        Guid financialYearId,
        VoucherType voucherType,
        Guid? seriesId = null,
        CancellationToken cancellationToken = default)
    {
        if (!tenantContext.HasCompany)
            throw new InvalidOperationException("Select a company before allocating a voucher number.");
        if (tenantContext.BranchId is { } selectedBranch && selectedBranch != branchId)
            throw new UnauthorizedAccessException("The selected branch is outside the current user's scope.");

        var ownsTransaction = db.Database.CurrentTransaction is null;
        await using var transaction = ownsTransaction
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            var lockedYearId = (await db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "tenancy"."financial_years"
                WHERE "Id" = {financialYearId}
                  AND "TenantId" = {tenantContext.TenantId}
                  AND "IsDeleted" = false
                FOR SHARE
                """).ToListAsync(cancellationToken)).SingleOrDefault();
            if (lockedYearId == Guid.Empty)
                throw new InvalidOperationException("The selected fiscal year is unavailable in this company.");

            var yearIsOpen = await db.Set<FinancialYear>().AsNoTracking()
                .AnyAsync(item => item.Id == lockedYearId && item.IsActive && !item.IsClosed, cancellationToken);
            if (!yearIsOpen)
                throw new InvalidOperationException("New voucher numbers cannot be allocated to an inactive or closed fiscal year.");

            var candidateId = seriesId ?? await db.Set<VoucherSeries>().AsNoTracking()
                .Where(item => item.BranchId == branchId && item.FinancialYearId == financialYearId
                    && item.VoucherType == voucherType && item.IsDefault && item.IsActive && item.AutoGenerateNumber)
                .Select(item => (Guid?)item.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (candidateId is null)
                throw new InvalidOperationException("No active default auto-numbering series is available for this branch, financial year, and voucher type.");

            var lockedId = (await db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value"
                FROM "tenancy"."voucher_series"
                WHERE "Id" = {candidateId.Value}
                  AND "TenantId" = {tenantContext.TenantId}
                  AND "BranchId" = {branchId}
                  AND "FinancialYearId" = {financialYearId}
                  AND "VoucherType" = {voucherType.ToString()}
                  AND "IsDeleted" = false
                FOR UPDATE
                """).ToListAsync(cancellationToken)).SingleOrDefault();
            if (lockedId == Guid.Empty)
                throw new InvalidOperationException("The selected voucher series is no longer available.");

            var series = await db.Set<VoucherSeries>().AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == lockedId && item.IsActive && item.AutoGenerateNumber
                    && (seriesId.HasValue || item.IsDefault), cancellationToken);
            if (series is null)
                throw new InvalidOperationException("The selected voucher series is inactive or is no longer the default. Refresh and retry.");

            while (true)
            {
                var sequence = (await db.Database.SqlQuery<long>($"""
                    UPDATE "tenancy"."voucher_series"
                    SET "CurrentNumber" = GREATEST("CurrentNumber", "StartingNumber" - 1) + 1,
                        "UpdatedAt" = now()
                    WHERE "Id" = {series.Id}
                      AND "TenantId" = {tenantContext.TenantId}
                      AND "IsDeleted" = false
                      AND "IsActive" = true
                      AND "AutoGenerateNumber" = true
                    RETURNING "CurrentNumber" AS "Value"
                    """).ToListAsync(cancellationToken)).SingleOrDefault();

                if (sequence == 0)
                    throw new InvalidOperationException("The selected voucher series was deactivated before a number could be allocated.");

                var number = FormatNumber(series, sequence);
                var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO "tenancy"."voucher_number_reservations"
                        ("Id", "TenantId", "CreatedByUserId", "CreatedAt", "IsDeleted", "VoucherSeriesId",
                         "FinancialYearId", "VoucherType", "DocumentNumber", "SequenceNumber")
                    VALUES
                        ({Guid.CreateVersion7()}, {tenantContext.TenantId}, {tenantContext.UserId}, {DateTime.UtcNow},
                         false, {series.Id}, {financialYearId}, {voucherType.ToString()}, {number}, {sequence})
                    ON CONFLICT ("TenantId", "FinancialYearId", "DocumentNumber")
                        WHERE "IsDeleted" = false
                    DO NOTHING
                    """, cancellationToken);

                if (inserted == 1)
                {
                    if (ownsTransaction) await transaction!.CommitAsync(cancellationToken);
                    return new VoucherNumberAllocation(series.Id, number, sequence);
                }
            }

        }
        catch
        {
            if (ownsTransaction && transaction is not null)
                await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static string FormatNumber(VoucherSeries series, long sequence)
    {
        var digits = sequence.ToString($"D{series.NumberLength}", CultureInfo.InvariantCulture);
        return $"{series.Prefix}-{digits}{series.Suffix}";
    }
}
