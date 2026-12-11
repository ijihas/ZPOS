// Phase 3 company settings through the API: profile (GSTIN → state), logo, tax and receipt settings, payment methods,
// document numbering (format and concurrency), the tax calculation endpoint and the max discount per role.
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.SharedKernel.Numbering;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class SettingsTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    [Fact]
    public async Task New_company_gets_default_settings_and_payment_methods()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);

        var tax = await _api.GetJsonAsync("/api/settings/tax", owner.Token);
        Assert.Equal("IndiaGST", tax.GetProperty("taxMode").GetString());
        Assert.True(tax.GetProperty("pricesIncludeTax").GetBoolean());
        Assert.Equal(18m, tax.GetProperty("defaultTaxRate").GetDecimal());
        Assert.Equal([0m, 5m, 12m, 18m, 28m], tax.GetProperty("allowedRates").EnumerateArray().Select(r => r.GetDecimal()));
        Assert.Equal("GSTIN", tax.GetProperty("taxNumberLabel").GetString());

        var methods = (await _api.GetJsonAsync("/api/settings/payment-methods", owner.Token)).EnumerateArray().ToList();
        Assert.Equal(["Cash", "Card", "Upi", "BankTransfer", "Credit"], methods.Select(m => m.GetProperty("kind").GetString()));

        var receipt = await _api.GetJsonAsync("/api/settings/receipt", owner.Token);
        Assert.True(receipt.GetProperty("showTaxBreakdown").GetBoolean());
        Assert.False(receipt.GetProperty("bilingual").GetBoolean());

        // India's financial year starts in April: the example number carries a two-year label like "2627".
        var numbering = (await _api.GetJsonAsync("/api/settings/numbering", owner.Token)).EnumerateArray().ToList();
        var laundry = numbering.Single(n => n.GetProperty("documentType").GetString() == "laundry.order");
        Assert.Equal(4, laundry.GetProperty("financialYearStartMonth").GetInt32());
        Assert.Matches(@"^LD-BR1-\d{4}-000001$", laundry.GetProperty("example").GetString()!);
        Assert.Contains(numbering, n => n.GetProperty("documentType").GetString() == "sales.invoice");
    }

    [Fact]
    public async Task Profile_update_takes_the_gst_state_from_the_gstin_and_rejects_a_bad_one()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var body = new Dictionary<string, object?>
        {
            ["name"] = "Clean & Co", ["industry"] = "laundry", ["address"] = "MG Road, Bengaluru", ["phone"] = "+91 80 4000 1234",
            ["email"] = "Hello@CleanCo.in", ["taxRegistrationNo"] = "29abcde1234f1z5", ["stateCode"] = "27",
        };

        var profile = await _api.PutJsonAsync("/api/settings/profile", body, owner.Token);
        Assert.Equal("29ABCDE1234F1Z5", profile.GetProperty("taxRegistrationNo").GetString());
        Assert.Equal("29", profile.GetProperty("stateCode").GetString()); // from the GSTIN, not the field
        Assert.Equal("hello@cleanco.in", profile.GetProperty("email").GetString());

        body["taxRegistrationNo"] = "NOT-A-GSTIN";
        var bad = await _api.PutAsync("/api/settings/profile", body, owner.Token);
        var problem = await AssertProblemAsync(bad, HttpStatusCode.BadRequest, "validation.failed");
        Assert.True(problem.GetProperty("errors").TryGetProperty("taxRegistrationNo", out _));
    }

    [Fact]
    public async Task Staff_can_read_settings_but_only_permitted_roles_change_them()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var cashier = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Cashier"));

        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/settings/payment-methods?activeOnly=true", cashier)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/settings/receipt", cashier)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await _api.PutAsync("/api/settings/receipt", new { header = "x", showLogo = true, showTaxBreakdown = true, bilingual = false }, cashier)).StatusCode);
    }

    [Fact]
    public async Task Tax_settings_accept_only_the_country_regime_and_its_rates()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);

        var bad = await _api.PutAsync("/api/settings/tax", new { taxMode = "IndiaGST", pricesIncludeTax = false, defaultTaxRate = 7 }, owner.Token);
        await AssertProblemAsync(bad, HttpStatusCode.BadRequest, "validation.failed");
        await AssertProblemAsync(await _api.PutAsync("/api/settings/tax", new { taxMode = "GCCVAT", pricesIncludeTax = false, defaultTaxRate = 5 }, owner.Token),
            HttpStatusCode.BadRequest, "validation.failed");

        var saved = await _api.PutJsonAsync("/api/settings/tax", new { taxMode = "IndiaGST", pricesIncludeTax = false, defaultTaxRate = 12 }, owner.Token);
        Assert.False(saved.GetProperty("pricesIncludeTax").GetBoolean());
        Assert.Equal(12m, saved.GetProperty("defaultTaxRate").GetDecimal());

        var none = await _api.PutJsonAsync("/api/settings/tax", new { taxMode = "None", pricesIncludeTax = true, defaultTaxRate = 18 }, owner.Token);
        Assert.Equal(0m, none.GetProperty("defaultTaxRate").GetDecimal());
        Assert.Equal(5, none.GetProperty("allowedRates").GetArrayLength()); // still offered for when the company registers
    }

    [Fact]
    public async Task Tax_calculation_uses_company_rules_and_the_customer_state()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        await _api.PutJsonAsync("/api/settings/profile", new { name = "GST Test", taxRegistrationNo = "29ABCDE1234F1Z5" }, owner.Token);
        await _api.PutJsonAsync("/api/settings/tax", new { taxMode = "IndiaGST", pricesIncludeTax = false, defaultTaxRate = 18 }, owner.Token);

        var lines = new[] { new { quantity = 2, unitPrice = 50 }, };
        var intra = await _api.PostJsonAsync("/api/tax/calculate", new { lines }, owner.Token);
        Assert.False(intra.GetProperty("interState").GetBoolean());
        var result = intra.GetProperty("result");
        Assert.Equal(118m, result.GetProperty("grandTotal").GetDecimal());
        Assert.Equal(9m, result.GetProperty("summary")[0].GetProperty("cgst").GetDecimal());

        // A Maharashtra customer (GSTIN 27…) is inter-state: IGST.
        var inter = await _api.PostJsonAsync("/api/tax/calculate", new { lines, customerTaxNumber = "27ABCDE1234F1Z5" }, owner.Token);
        Assert.True(inter.GetProperty("interState").GetBoolean());
        Assert.Equal(18m, inter.GetProperty("result").GetProperty("summary")[0].GetProperty("igst").GetDecimal());

        var invalid = await _api.PostAsync("/api/tax/calculate", new { lines = new[] { new { quantity = 0, unitPrice = 50 } } }, owner.Token);
        await AssertProblemAsync(invalid, HttpStatusCode.BadRequest, "validation.failed");
    }

    [Fact]
    public async Task Payment_methods_can_be_added_but_built_ins_and_the_last_active_one_are_protected()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var methods = (await _api.GetJsonAsync("/api/settings/payment-methods", owner.Token)).EnumerateArray().ToList();
        var cash = methods.Single(m => m.GetProperty("kind").GetString() == "Cash").GetProperty("id").GetGuid();

        var wallet = await _api.PostJsonAsync("/api/settings/payment-methods", new { kind = "Wallet", name = "Paytm", asksForReference = true }, owner.Token);
        Assert.Equal(5, wallet.GetProperty("sortOrder").GetInt32());
        await AssertProblemAsync(await _api.PostAsync("/api/settings/payment-methods", new { kind = "Wallet", name = "paytm" }, owner.Token),
            HttpStatusCode.Conflict, "payment_method.name_taken");
        await AssertProblemAsync(await _api.PostAsync("/api/settings/payment-methods", new { kind = "Cash", name = "More cash" }, owner.Token),
            HttpStatusCode.BadRequest, "validation.failed");
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, $"/api/settings/payment-methods/{cash}", null, owner.Token),
            HttpStatusCode.Conflict, "payment_method.built_in");

        Assert.Equal(HttpStatusCode.NoContent,
            (await _api.SendAsync(HttpMethod.Delete, $"/api/settings/payment-methods/{wallet.GetProperty("id").GetGuid()}", null, owner.Token)).StatusCode);

        // Switch everything off except cash, then cash cannot be switched off.
        foreach (var m in methods.Where(m => m.GetProperty("id").GetGuid() != cash))
            await _api.PutJsonAsync($"/api/settings/payment-methods/{m.GetProperty("id").GetGuid()}",
                new { kind = m.GetProperty("kind").GetString(), name = m.GetProperty("name").GetString(), isActive = false }, owner.Token);
        await AssertProblemAsync(await _api.PutAsync($"/api/settings/payment-methods/{cash}", new { kind = "Cash", name = "Cash", isActive = false }, owner.Token),
            HttpStatusCode.Conflict, "payment_method.last_active");
        Assert.Single((await _api.GetJsonAsync("/api/settings/payment-methods?activeOnly=true", owner.Token)).EnumerateArray());
    }

    [Fact]
    public async Task Numbering_rules_change_the_format_and_concurrent_numbers_are_unique()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);

        var rule = await _api.PutJsonAsync("/api/settings/numbering/sales.invoice",
            new { prefix = "fm", padding = 4, includeBranchCode = false, includeFinancialYear = true }, owner.Token);
        Assert.Matches(@"^FM-\d{4}-0001$", rule.GetProperty("example").GetString()!);
        await AssertProblemAsync(await _api.PutAsync("/api/settings/numbering/sales.invoice",
            new { prefix = "F M", padding = 6, includeBranchCode = true, includeFinancialYear = true }, owner.Token), HttpStatusCode.BadRequest, "validation.failed");
        await AssertProblemAsync(await _api.PutAsync("/api/settings/numbering/nope",
            new { prefix = "X", padding = 6, includeBranchCode = true, includeFinancialYear = true }, owner.Token), HttpStatusCode.NotFound, "numbering.unknown_type");

        // 25 numbers issued at once (each in its own scope, like separate requests): all distinct, 1..25.
        var date = new DateTime(2026, 12, 8, 6, 0, 0, DateTimeKind.Utc);
        var numbers = await Task.WhenAll(Enumerable.Range(0, 25).Select(async _ =>
        {
            await using var scope = fixture.Factory.Services.CreateAsyncScope();
            var tenant = scope.ServiceProvider.GetRequiredService<TenantContext>(); tenant.SetUser(owner.UserId); tenant.SetCompany(owner.CompanyId, owner.HeadOfficeId);
            return await scope.ServiceProvider.GetRequiredService<IDocumentNumbers>().NextAsync(owner.HeadOfficeId, "laundry.order", date);
        }));
        Assert.Equal(25, numbers.Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 25).Select(n => $"LD-BR1-2627-{n:000000}").Order(), numbers.Order());

        // A new financial year (India: from 1 April) starts again at 1.
        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var tenant = scope.ServiceProvider.GetRequiredService<TenantContext>(); tenant.SetUser(owner.UserId); tenant.SetCompany(owner.CompanyId, owner.HeadOfficeId);
            var next = await scope.ServiceProvider.GetRequiredService<IDocumentNumbers>()
                .NextAsync(owner.HeadOfficeId, "laundry.order", new DateTime(2027, 4, 1, 0, 0, 0, DateTimeKind.Utc));
            Assert.Equal("LD-BR1-2728-000001", next);
        }
    }

    [Fact]
    public async Task Logo_upload_accepts_png_serves_it_publicly_and_refuses_other_files()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4];

        var uploaded = await ReadAsync(await UploadAsync(owner.Token, png, "logo.png"));
        var url = uploaded.GetProperty("logoUrl").GetString()!;
        Assert.StartsWith($"/api/company-logos/{owner.CompanyId:N}/", url);

        var served = await _api.Http.GetAsync(url); // anonymous
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType!.MediaType);
        Assert.Equal(png, await served.Content.ReadAsByteArrayAsync());

        await AssertProblemAsync(await UploadAsync(owner.Token, "<svg onload=alert(1)>"u8.ToArray(), "logo.png"), HttpStatusCode.BadRequest, "validation.failed");
        await AssertProblemAsync(await UploadAsync(owner.Token, new byte[600 * 1024], "big.png"), HttpStatusCode.BadRequest, "validation.failed");

        var removed = await ReadAsync(await _api.SendAsync(HttpMethod.Delete, "/api/settings/logo", null, owner.Token));
        Assert.Equal(JsonValueKind.Null, removed.GetProperty("logoUrl").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Http.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Http.GetAsync($"/api/company-logos/{owner.CompanyId:N}/..%2F..%2Fsecret.png")).StatusCode);
    }

    [Fact]
    public async Task Role_discount_limits_are_editable_except_the_owner_and_show_in_me()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var roles = (await _api.GetJsonAsync("/api/roles", owner.Token)).EnumerateArray().ToList();
        decimal Limit(string role) => roles.Single(r => r.GetProperty("systemRole").GetString() == role).GetProperty("maxDiscountPercent").GetDecimal();
        Assert.Equal((100m, 50m, 10m, 0m), (Limit("Owner"), Limit("Manager"), Limit("Cashier"), Limit("Staff")));

        var cashierRole = await _api.RoleIdAsync(owner.Token, "Cashier");
        var updated = await _api.PutJsonAsync($"/api/roles/{cashierRole}/discount", new { maxDiscountPercent = 15 }, owner.Token);
        Assert.Equal(15m, updated.GetProperty("maxDiscountPercent").GetDecimal());
        await AssertProblemAsync(await _api.PutAsync($"/api/roles/{cashierRole}/discount", new { maxDiscountPercent = 101 }, owner.Token),
            HttpStatusCode.BadRequest, "validation.failed");
        await AssertProblemAsync(await _api.PutAsync($"/api/roles/{await _api.RoleIdAsync(owner.Token, "Owner")}/discount", new { maxDiscountPercent = 5 }, owner.Token),
            HttpStatusCode.Conflict, "role.owner_locked");

        var cashier = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Cashier"));
        var me = await _api.GetJsonAsync("/api/auth/me", cashier);
        Assert.Equal(15m, me.GetProperty("company").GetProperty("maxDiscountPercent").GetDecimal());
    }

    private Task<HttpResponseMessage> UploadAsync(string token, byte[] bytes, string fileName)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "file", fileName);
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/settings/logo") { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _api.Http.SendAsync(request);
    }
}
