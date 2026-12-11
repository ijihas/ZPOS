using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.IntegrationTests;

public class VoucherSeriesTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Provisioning_copies_series_configuration_and_resets_only_the_new_year_counter()
    {
        var companyId = await CreateCompanyAsync();
        await using var scope = fixture.ScopeFor(companyId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var branch = new Branch { Name = "Head Office", Code = "HO", IsHeadOffice = true };
        var previousYear = new FinancialYear
        {
            Name = "2025",
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 12, 31),
            IsActive = false,
        };
        db.AddRange(branch, previousYear);
        await db.SaveChangesAsync();

        var priorSeries = VoucherSeriesDefaults.CreateForBranch(branch.Id, previousYear.Id);
        var priorSalesSeries = priorSeries.Single(item => item.VoucherType == VoucherType.SalesInvoice);
        priorSalesSeries.SeriesName = "Retail";
        priorSalesSeries.Prefix = "RET";
        priorSalesSeries.Suffix = "A";
        priorSalesSeries.StartingNumber = 5;
        priorSalesSeries.CurrentNumber = 72;
        priorSalesSeries.NumberLength = 9;
        db.AddRange(priorSeries);
        await db.SaveChangesAsync();

        var nextYear = new FinancialYear
        {
            Name = "2026",
            StartDate = new DateOnly(2026, 1, 1),
            EndDate = new DateOnly(2026, 12, 31),
            IsActive = true,
        };
        db.Add(nextYear);
        await db.SaveChangesAsync();

        await scope.ServiceProvider.GetRequiredService<VoucherSeriesProvisioner>()
            .ProvisionFinancialYearAsync(nextYear, [branch], previousYear);
        await scope.ServiceProvider.GetRequiredService<VoucherSeriesProvisioner>()
            .ProvisionFinancialYearAsync(nextYear, [branch], previousYear);
        await db.SaveChangesAsync();

        var copied = await db.Set<VoucherSeries>().SingleAsync(item =>
            item.FinancialYearId == nextYear.Id && item.VoucherType == VoucherType.SalesInvoice);
        Assert.Equal("Retail", copied.SeriesName);
        Assert.Equal("RET", copied.Prefix);
        Assert.Equal("A", copied.Suffix);
        Assert.Equal(5, copied.StartingNumber);
        Assert.Equal(0, copied.CurrentNumber);
        Assert.Equal(9, copied.NumberLength);
        Assert.Equal(72, priorSalesSeries.CurrentNumber);
        Assert.Equal(VoucherTypes.All.Count, await db.Set<VoucherSeries>()
            .CountAsync(item => item.FinancialYearId == nextYear.Id && item.BranchId == branch.Id));
    }

    [Fact]
    public async Task Allocator_rejects_inactive_or_closed_fiscal_years()
    {
        var companyId = await CreateCompanyAsync();
        var branch = new Branch { Name = "Head Office", Code = "HO", IsHeadOffice = true };
        var year = new FinancialYear
        {
            Name = "Closed 2025",
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 12, 31),
            IsActive = false,
            IsClosed = true,
        };
        var series = new VoucherSeries
        {
            BranchId = branch.Id,
            FinancialYearId = year.Id,
            VoucherType = VoucherType.SalesInvoice,
            SeriesName = "Retail",
            Prefix = "RET",
            IsActive = true,
        };

        await using (var setupScope = fixture.ScopeFor(companyId))
        {
            var db = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AddRange(branch, year, series);
            await db.SaveChangesAsync();
        }

        await using var allocationScope = fixture.ScopeFor(companyId);
        var allocator = allocationScope.ServiceProvider.GetRequiredService<IVoucherNumberAllocator>();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            allocator.AllocateAsync(branch.Id, year.Id, VoucherType.SalesInvoice, series.Id));
    }

    [Fact]
    public async Task Only_one_default_fiscal_year_is_allowed_per_company()
    {
        var companyId = await CreateCompanyAsync();
        await using var scope = fixture.ScopeFor(companyId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(new FinancialYear
        {
            Name = "FY 2025",
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 12, 31),
            IsDefault = true,
        });
        await db.SaveChangesAsync();

        db.Add(new FinancialYear
        {
            Name = "FY 2026",
            StartDate = new DateOnly(2026, 1, 1),
            EndDate = new DateOnly(2026, 12, 31),
            IsDefault = true,
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Allocations_are_atomic_and_document_numbers_are_unique_across_series_and_branches()
    {
        var companyId = await CreateCompanyAsync();
        var branchA = new Branch { Name = "Head Office", Code = "HO", IsHeadOffice = true };
        var branchB = new Branch { Name = "Metro", Code = "MH" };
        var year = new FinancialYear
        {
            Name = "2026",
            StartDate = new DateOnly(2026, 1, 1),
            EndDate = new DateOnly(2026, 12, 31),
            IsActive = true,
        };
        var salesA = new VoucherSeries
        {
            BranchId = branchA.Id,
            FinancialYearId = year.Id,
            VoucherType = VoucherType.SalesInvoice,
            SeriesName = "Retail",
            Prefix = "RET",
            IsDefault = true,
        };
        var wholesale = new VoucherSeries
        {
            BranchId = branchA.Id,
            FinancialYearId = year.Id,
            VoucherType = VoucherType.SalesInvoice,
            SeriesName = "Wholesale",
            Prefix = "WHL",
            IsDefault = false,
        };
        var salesB = new VoucherSeries
        {
            BranchId = branchB.Id,
            FinancialYearId = year.Id,
            VoucherType = VoucherType.SalesInvoice,
            SeriesName = "Retail",
            Prefix = "RET",
            IsDefault = true,
        };

        await using (var setupScope = fixture.ScopeFor(companyId))
        {
            var db = setupScope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AddRange(branchA, branchB, year, salesA, wholesale, salesB);
            await db.SaveChangesAsync();
        }

        var allocations = await Task.WhenAll(Enumerable.Range(0, 60).Select(async index =>
        {
            var branchId = index % 3 == 2 ? branchB.Id : branchA.Id;
            var seriesId = (index % 3) switch
            {
                0 => salesA.Id,
                1 => wholesale.Id,
                _ => salesB.Id,
            };
            await using var allocationScope = fixture.ScopeFor(companyId);
            var allocator = allocationScope.ServiceProvider.GetRequiredService<IVoucherNumberAllocator>();
            return await allocator.AllocateAsync(branchId, year.Id, VoucherType.SalesInvoice, seriesId);
        }));

        Assert.Equal(allocations.Length, allocations.Select(item => item.DocumentNumber).Distinct().Count());
        var wholesaleNumbers = allocations.Where(item => item.SeriesId == wholesale.Id).ToArray();
        Assert.Equal(Enumerable.Range(1, wholesaleNumbers.Length).Select(number => (long)number).Order(),
            wholesaleNumbers.Select(item => item.SequenceNumber).Order());

        await using var verifyScope = fixture.ScopeFor(companyId);
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(allocations.Length, await verifyDb.Set<VoucherNumberReservation>().CountAsync());
    }

    private async Task<Guid> CreateCompanyAsync()
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var company = new Company
        {
            Name = "Voucher Series Test",
            Code = $"VS-{Guid.NewGuid():N}"[..11],
        };
        db.Add(company);
        await db.SaveChangesAsync();
        return company.Id;
    }
}
