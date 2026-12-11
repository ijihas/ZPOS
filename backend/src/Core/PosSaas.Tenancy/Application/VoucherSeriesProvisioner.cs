using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed class VoucherSeriesProvisioner(AppDbContext db)
{
    public async Task ProvisionBranchAsync(
        Guid branchId,
        Guid financialYearId,
        IEnumerable<VoucherSeries>? templates = null,
        CancellationToken cancellationToken = default)
    {
        var existingTypes = await db.Set<VoucherSeries>()
            .Where(item => item.BranchId == branchId && item.FinancialYearId == financialYearId)
            .Select(item => item.VoucherType)
            .ToListAsync(cancellationToken);
        // Series added earlier in this unit of work count too, so provisioning twice before saving adds nothing new.
        existingTypes.AddRange(db.ChangeTracker.Entries<VoucherSeries>()
            .Where(entry => entry.State == EntityState.Added
                            && entry.Entity.BranchId == branchId && entry.Entity.FinancialYearId == financialYearId)
            .Select(entry => entry.Entity.VoucherType));
        var existing = existingTypes.ToHashSet();
        var sources = templates?.ToList() ?? [];

        var copied = sources
            .Where(item => !existing.Contains(item.VoucherType))
            .Select(item => VoucherSeriesDefaults.CopyToBranch(item, branchId, financialYearId))
            .ToList();
        var copiedTypes = copied.Select(item => item.VoucherType).ToHashSet();
        var defaults = VoucherSeriesDefaults.CreateForBranch(branchId, financialYearId)
            .Where(item => !existing.Contains(item.VoucherType) && !copiedTypes.Contains(item.VoucherType));

        db.AddRange(copied);
        db.AddRange(defaults);
    }

    public async Task ProvisionFinancialYearAsync(
        FinancialYear financialYear,
        IReadOnlyCollection<Branch> activeBranches,
        FinancialYear? previousYear,
        CancellationToken cancellationToken = default)
    {
        var previousSeries = previousYear is null
            ? []
            : await db.Set<VoucherSeries>()
                .Where(item => item.FinancialYearId == previousYear.Id && activeBranches.Select(branch => branch.Id).Contains(item.BranchId))
                .ToListAsync(cancellationToken);

        foreach (var branch in activeBranches)
        {
            var templates = previousSeries.Where(item => item.BranchId == branch.Id).ToArray();
            await ProvisionBranchAsync(branch.Id, financialYear.Id, templates, cancellationToken);
        }
    }
}
