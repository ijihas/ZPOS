// The ERP screens' server side after the merge: company creation with the creation screen's fields (head office,
// financial year, voucher series, embedded logo), and the voucher-series / financial-year lists those screens read.
using System.Net;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class ErpScreensApiTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    private static readonly string TinyPng = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

    [Fact]
    public async Task The_creation_screen_fields_set_up_the_head_office_financial_year_and_voucher_series()
    {
        var signup = await _api.SignupAsync(UniqueEmail("erp"));
        var userToken = signup.GetProperty("accessToken").GetString()!;

        var created = await _api.PostJsonAsync("/api/companies", new
        {
            name = UniqueName("Gulf Retail"),
            businessType = "Retail",
            countryCode = "BH",
            baseCurrency = "BHD",
            mobileNumber = "+973 1700 0000",
            emailAddress = "office@gulf-retail.test",
            addressLine1 = "Road 12",
            city = "Manama",
            financialYearStartDate = "2026-01-01",
            financialYearEndDate = "2026-12-31",
            branchName = "Manama Main",
            branchCode = "mnm",
            taxType = "VAT",
            taxRegistrationNumber = "200000000000003",
            defaultTaxRate = 10,
            taxInclusivePricing = false,
            taxExclusivePricing = true,
            logoUrl = TinyPng,
        }, userToken);

        var company = created.GetProperty("company");
        Assert.Equal("BHD", company.GetProperty("currency").GetString());
        Assert.Equal("retail", company.GetProperty("industry").GetString());
        Assert.StartsWith("/api/company-logos/", company.GetProperty("logoUrl").GetString());
        var token = created.GetProperty("session").GetProperty("accessToken").GetString()!;

        var branches = await _api.GetJsonAsync("/api/branches", token);
        var headOffice = Assert.Single(branches.EnumerateArray());
        Assert.Equal("Manama Main", headOffice.GetProperty("name").GetString());
        Assert.Equal("MNM", headOffice.GetProperty("code").GetString());

        var tax = await _api.GetJsonAsync("/api/settings/tax", token);
        Assert.False(tax.GetProperty("pricesIncludeTax").GetBoolean());
        Assert.Equal(10m, tax.GetProperty("defaultTaxRate").GetDecimal());

        var year = Assert.Single((await _api.GetJsonAsync("/api/financial-years", token)).EnumerateArray());
        Assert.Equal("2026-01-01", year.GetProperty("startDate").GetString());
        Assert.True(year.GetProperty("isDefault").GetBoolean());

        var series = (await _api.GetJsonAsync($"/api/voucher-series?financialYearId={year.GetProperty("id").GetGuid()}", token)).EnumerateArray().ToList();
        Assert.Equal(17, series.Count);
        var sales = series.Single(s => s.GetProperty("voucherType").GetString() == "SalesInvoice");
        Assert.Equal("Sales Invoice", sales.GetProperty("voucherTypeName").GetString());
        Assert.Equal("SI", sales.GetProperty("prefix").GetString());
        Assert.Equal("Manama Main", sales.GetProperty("branchName").GetString());
    }

    [Fact]
    public async Task A_new_branch_gets_the_head_office_series_for_the_open_year()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var branch = await _api.PostJsonAsync("/api/branches", new { name = "Second shop" }, owner.Token);
        var branchId = branch.GetProperty("id").GetGuid();

        var series = (await _api.GetJsonAsync("/api/voucher-series", owner.Token)).EnumerateArray()
            .Where(s => s.GetProperty("branchId").GetGuid() == branchId).ToList();
        Assert.Equal(17, series.Count);
    }

    [Fact]
    public async Task Bad_creation_screen_values_are_field_errors()
    {
        var signup = await _api.SignupAsync(UniqueEmail("erp"));
        var response = await _api.PostAsync("/api/companies", new
        {
            name = UniqueName("Bad"),
            countryCode = "BH",
            emailAddress = "not-an-email",
            financialYearStartDate = "2026-12-31",
            financialYearEndDate = "2026-01-01",
            logoUrl = "data:image/gif;base64,R0lGOD",
        }, signup.GetProperty("accessToken").GetString());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("emailAddress", out _));
        Assert.True(errors.TryGetProperty("financialYearEndDate", out _));
        Assert.True(errors.TryGetProperty("logoUrl", out _));
    }
}
