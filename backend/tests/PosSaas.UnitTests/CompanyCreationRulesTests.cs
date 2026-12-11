using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.UnitTests;

public class CompanyCreationRulesTests
{
    [Fact]
    public void Valid_company_setup_is_accepted()
    {
        Assert.Empty(CompanyCreationRules.Validate(ValidRequest()));
    }

    [Fact]
    public void Only_name_and_country_are_needed()
    {
        Assert.Empty(CompanyCreationRules.Validate(new CreateCompanyRequest("Example Co", "BH")));
    }

    [Fact]
    public void Bad_iso_codes_and_inverted_dates_are_reported()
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
    public void A_financial_year_longer_than_a_year_or_half_given_is_refused()
    {
        Assert.Contains("financialYearEndDate", CompanyCreationRules.Validate(ValidRequest() with { FinancialYearEndDate = new DateOnly(2027, 6, 30) }).Keys);
        Assert.Contains("financialYearEndDate", CompanyCreationRules.Validate(ValidRequest() with { FinancialYearEndDate = null }).Keys);
    }

    [Fact]
    public void Pricing_cannot_be_both_inclusive_and_exclusive()
    {
        var errors = CompanyCreationRules.Validate(ValidRequest() with { TaxInclusivePricing = true, TaxExclusivePricing = true });
        Assert.Contains("taxPricing", errors.Keys);
    }

    [Fact]
    public void Logo_must_be_a_web_address_or_an_embedded_png_or_jpeg()
    {
        var png = "data:image/png;base64," + Convert.ToBase64String([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0]);
        Assert.DoesNotContain("logoUrl", CompanyCreationRules.Validate(ValidRequest() with { LogoUrl = png }).Keys);
        Assert.DoesNotContain("logoUrl", CompanyCreationRules.Validate(ValidRequest() with { LogoUrl = "https://example.com/logo.png" }).Keys);
        Assert.Contains("logoUrl", CompanyCreationRules.Validate(ValidRequest() with { LogoUrl = "data:image/gif;base64,R0lGOD" }).Keys);
    }

    [Fact]
    public void Screen_and_api_names_resolve_to_the_same_values()
    {
        var request = new CreateCompanyRequest("Example Co", null, CountryCode: " bh ", BaseCurrency: "BHD", TaxRegistrationNumber: "200", BusinessType: "Retail");
        Assert.Equal("bh", request.EffectiveCountry);
        Assert.Equal("BHD", request.EffectiveCurrency);
        Assert.Equal("200", request.EffectiveTaxNumber);
        Assert.Equal("retail", request.EffectiveIndustry);
        Assert.True(Industries.IsKnown(request.EffectiveIndustry));
    }

    private static CreateCompanyRequest ValidRequest() => new(
        "Example Co",
        null,
        DefaultLanguage: "en",
        FinancialYearStartDate: new DateOnly(2026, 1, 1),
        FinancialYearEndDate: new DateOnly(2026, 12, 31),
        MobileNumber: "+973 12345678",
        EmailAddress: "office@example.com",
        CountryCode: "BH",
        BaseCurrency: "BHD",
        BranchName: "Head Office",
        BranchCode: "HO",
        TaxType: "VAT",
        DefaultTaxRate: 10,
        TaxExclusivePricing: true,
        BusinessType: "Retail");
}
