using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.UnitTests;

public class CompanyCreationRulesTests
{
    [Fact]
    public void Valid_company_setup_is_accepted()
    {
        var errors = CompanyCreationRules.Validate(ValidRequest());

        Assert.Empty(errors);
    }

    [Fact]
    public void Missing_iso_codes_and_inverted_dates_are_reported()
    {
        var request = ValidRequest() with
        {
            CountryCode = "Bahrain",
            BaseCurrency = "BHDX",
            FinancialYearStartDate = new DateOnly(2026, 12, 31),
            FinancialYearEndDate = new DateOnly(2026, 1, 1),
        };

        var errors = CompanyCreationRules.Validate(request);

        Assert.Contains("countryCode", errors.Keys);
        Assert.Contains("baseCurrency", errors.Keys);
        Assert.Contains("financialYearEndDate", errors.Keys);
    }

    [Fact]
    public void No_tax_does_not_require_a_rate_but_pricing_mode_must_be_exclusive()
    {
        var request = ValidRequest() with
        {
            TaxType = "NoTax",
            DefaultTaxRate = null,
            TaxInclusivePricing = false,
            TaxExclusivePricing = false,
        };

        var errors = CompanyCreationRules.Validate(request);

        Assert.DoesNotContain("defaultTaxRate", errors.Keys);
        Assert.Contains("taxPricing", errors.Keys);
    }

    private static CreateCompanyRequest ValidRequest() => new(
        "Example Co",
        null,
        BusinessType.Retail,
        "en",
        null,
        new DateOnly(2026, 1, 1),
        new DateOnly(2026, 12, 31),
        MobileNumber: "+973 12345678",
        EmailAddress: "office@example.com",
        CountryCode: "BH",
        BaseCurrency: "BHD",
        BranchName: "Head Office",
        BranchCode: "HO",
        TaxType: "VAT",
        DefaultTaxRate: 10,
        TaxExclusivePricing: true);
}
