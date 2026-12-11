using PosSaas.Tenancy.Application;

namespace PosSaas.UnitTests;

public class FinancialYearRulesTests
{
    [Fact]
    public void Required_fields_are_reported()
    {
        var errors = FinancialYearRules.Validate(new FinancialYearRequest(null, null, null));

        Assert.Contains("name", errors.Keys);
        Assert.Contains("startDate", errors.Keys);
        Assert.Contains("endDate", errors.Keys);
    }

    [Fact]
    public void Start_date_must_not_follow_end_date()
    {
        var errors = FinancialYearRules.Validate(new FinancialYearRequest(
            "FY 2026", new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1)));

        Assert.Contains("endDate", errors.Keys);
    }

    [Fact]
    public void Custom_fiscal_year_ranges_are_valid()
    {
        var errors = FinancialYearRules.Validate(new FinancialYearRequest(
            "FY 2026-2027", new DateOnly(2026, 4, 1), new DateOnly(2027, 3, 31)));

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(2026, 1, 1, 2026, 12, 31, 2026, 12, 31, true)]
    [InlineData(2026, 1, 1, 2026, 6, 30, 2026, 7, 1, false)]
    public void Date_ranges_overlap_only_when_their_boundaries_intersect(
        int startYear, int startMonth, int startDay,
        int endYear, int endMonth, int endDay,
        int otherStartYear, int otherStartMonth, int otherStartDay,
        bool expected)
    {
        var overlaps = FinancialYearRules.Overlaps(
            new DateOnly(startYear, startMonth, startDay),
            new DateOnly(endYear, endMonth, endDay),
            new DateOnly(otherStartYear, otherStartMonth, otherStartDay),
            new DateOnly(2027, 3, 31));

        Assert.Equal(expected, overlaps);
    }

    [Fact]
    public void Default_year_must_be_active_and_open()
    {
        var errors = FinancialYearRules.Validate(new FinancialYearRequest(
            "FY 2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31),
            IsActive: false, IsDefault: true));

        Assert.Contains("isDefault", errors.Keys);
    }
}
