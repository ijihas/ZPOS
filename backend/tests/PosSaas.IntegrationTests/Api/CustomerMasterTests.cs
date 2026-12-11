// Customer Master on the server: codes, the new profile fields, opening balance, filters, summary cards and CSV
// import; and numbers without the financial year (codes) never restarting in a new year.
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.SharedKernel.Numbering;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class CustomerMasterTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    private static string Phone() => "98" + Random.Shared.Next(10_000_000, 99_999_999);

    [Fact]
    public async Task Customers_get_codes_and_keep_the_master_fields()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var first = await _api.PostJsonAsync("/api/customers", new
        {
            name = "Ahmed Ali", phone = Phone(), nameAr = "Ø£Ø­Ù…Ø¯ Ø¹Ù„ÙŠ", whatsApp = Phone(), type = "Vip", country = "Bahrain",
            paymentTermsDays = 30, openingBalance = 125.50m, loyaltyPoints = 40, isActive = true,
        }, owner.Token);
        Assert.Equal("CUS-000001", first.GetProperty("code").GetString());
        Assert.Equal("Vip", first.GetProperty("type").GetString());
        Assert.Equal("Ø£Ø­Ù…Ø¯ Ø¹Ù„ÙŠ", first.GetProperty("nameAr").GetString());
        Assert.Equal(30, first.GetProperty("paymentTermsDays").GetInt32());
        Assert.Equal(125.50m, first.GetProperty("balance").GetDecimal()); // the opening balance is owed

        var second = await _api.PostJsonAsync("/api/customers", new { name = "Fatima", phone = Phone(), code = "vip-7" }, owner.Token);
        Assert.Equal("VIP-7", second.GetProperty("code").GetString());
        await AssertProblemAsync(await _api.PostAsync("/api/customers", new { name = "Dup", phone = Phone(), code = "VIP-7" }, owner.Token),
            HttpStatusCode.Conflict, "customer.code_taken");
        var third = await _api.PostJsonAsync("/api/customers", new { name = "Sara", phone = Phone() }, owner.Token);
        Assert.Equal("CUS-000002", third.GetProperty("code").GetString());

        // Correcting the opening balance moves the balance by the difference.
        var id = first.GetProperty("id").GetGuid();
        var updated = await _api.PutJsonAsync($"/api/customers/{id}", new
        {
            name = "Ahmed Ali", phone = first.GetProperty("phone").GetString(), type = "Vip", openingBalance = 100m, loyaltyPoints = 40, isActive = false,
        }, owner.Token);
        Assert.Equal(100m, updated.GetProperty("balance").GetDecimal());
        Assert.False(updated.GetProperty("isActive").GetBoolean());
        Assert.Equal("CUS-000001", updated.GetProperty("code").GetString());

        // Filters and the summary cards.
        var vip = await _api.GetJsonAsync("/api/customers?type=Vip", owner.Token);
        Assert.Equal(1, vip.GetProperty("total").GetInt32());
        Assert.Equal(1, (await _api.GetJsonAsync("/api/customers?search=cus-000002", owner.Token)).GetProperty("total").GetInt32());
        var summary = await _api.GetJsonAsync("/api/customers/summary", owner.Token);
        Assert.Equal(3, summary.GetProperty("total").GetInt32());
        Assert.Equal(3, summary.GetProperty("newThisMonth").GetInt32());
        Assert.Equal(1, summary.GetProperty("vip").GetInt32());
        Assert.Equal(100m, summary.GetProperty("outstanding").GetDecimal());
        Assert.Equal(1, summary.GetProperty("withBalance").GetInt32());
        Assert.Equal(40, summary.GetProperty("loyaltyPoints").GetInt64());
    }

    [Fact]
    public async Task Import_creates_the_good_rows_and_reports_the_rest()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var taken = Phone();
        await _api.PostJsonAsync("/api/customers", new { name = "Existing", phone = taken }, owner.Token);

        var result = await _api.PostJsonAsync("/api/customers/import", new
        {
            rows = new object[]
            {
                new { name = "Row one", phone = Phone(), type = "Wholesale" },
                new { name = "", phone = Phone() },
                new { name = "Row three", phone = taken },
                new { name = "Row four", phone = Phone(), email = "not-an-email" },
                new { name = "Row five", phone = Phone() },
            },
        }, owner.Token);

        Assert.Equal(2, result.GetProperty("created").GetInt32());
        var errors = result.GetProperty("errors").EnumerateArray().ToList();
        Assert.Contains(errors, e => e.GetProperty("row").GetInt32() == 2 && e.GetProperty("field").GetString() == "name");
        Assert.Contains(errors, e => e.GetProperty("row").GetInt32() == 3);
        Assert.Contains(errors, e => e.GetProperty("row").GetInt32() == 4 && e.GetProperty("field").GetString() == "email");
        Assert.All(errors, e => Assert.False(string.IsNullOrWhiteSpace(e.GetProperty("message").GetString())));
        Assert.Equal(3, (await _api.GetJsonAsync("/api/customers", owner.Token)).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Codes_without_the_year_continue_in_a_new_financial_year()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        async Task<string> NextAsync(DateTime date)
        {
            await using var scope = fixture.Factory.Services.CreateAsyncScope();
            var tenant = scope.ServiceProvider.GetRequiredService<TenantContext>();
            tenant.SetUser(owner.UserId);
            tenant.SetCompany(owner.CompanyId, owner.HeadOfficeId);
            return await scope.ServiceProvider.GetRequiredService<IDocumentNumbers>().NextAsync(owner.HeadOfficeId, "inventory.supplier", date);
        }

        Assert.Equal("SUP-000001", await NextAsync(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.Equal("SUP-000002", await NextAsync(new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc)));
        // India's year starts in April: this is the next financial year, and the code still goes on.
        Assert.Equal("SUP-000003", await NextAsync(new DateTime(2027, 4, 2, 0, 0, 0, DateTimeKind.Utc)));
    }
}
