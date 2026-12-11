// Customers through the API (spec 5.4): create with addresses and tags, unique phone per company, search by phone or
// name, GSTIN → state, credit limit behind its own permission, soft delete, and isolation between companies.
using System.Net;
using System.Text.Json;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class CustomerTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    [Fact]
    public async Task Create_normalizes_the_phone_takes_the_state_from_the_gstin_and_keeps_addresses_and_tags()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);

        var created = await _api.PostJsonAsync("/api/customers", new
        {
            name = "Anita Rao",
            phone = "098450 12345",
            alternatePhone = "+91 80 4000 1111",
            email = "Anita@Example.com",
            taxNumber = "27abcde1234f1z5",
            tags = new[] { "VIP", "vip", " corporate " },
            preferredLanguage = "en",
            addresses = new[]
            {
                new { label = "Home", line = "12 MG Road", city = "Pune", postalCode = "411001", isDefault = false },
                new { label = "Office", line = "Tech Park", city = "Pune", postalCode = (string?)null, isDefault = true },
            },
        }, owner.Token);

        Assert.Equal("9845012345", created.GetProperty("phone").GetString());
        Assert.Equal("+918040001111", created.GetProperty("alternatePhone").GetString());
        Assert.Equal("anita@example.com", created.GetProperty("email").GetString());
        Assert.Equal("27", created.GetProperty("stateCode").GetString());
        Assert.Equal(["vip", "corporate"], created.GetProperty("tags").EnumerateArray().Select(t => t.GetString()));
        var addresses = created.GetProperty("addresses").EnumerateArray().ToList();
        Assert.Equal("Office", addresses[0].GetProperty("label").GetString()); // the default first
        Assert.True(addresses[0].GetProperty("isDefault").GetBoolean());
        Assert.Equal(0m, created.GetProperty("balance").GetDecimal());
        Assert.Equal(JsonValueKind.Null, created.GetProperty("creditLimit").ValueKind);

        // Same number written differently is the same customer.
        await AssertProblemAsync(await _api.PostAsync("/api/customers", new { name = "Someone", phone = "98450-12345" }, owner.Token),
            HttpStatusCode.Conflict, "customer.phone_taken");

        // Editing: drop the home address, keep the office one by id.
        var id = created.GetProperty("id").GetGuid();
        var office = addresses[0].GetProperty("id").GetGuid();
        var updated = await _api.PutJsonAsync($"/api/customers/{id}", new
        {
            name = "Anita R.", phone = "9845012345", taxNumber = "", stateCode = "29",
            addresses = new[] { new { id = office, label = "Office", line = "Tech Park, Tower B", city = "Pune", isDefault = true } },
        }, owner.Token);
        var kept = Assert.Single(updated.GetProperty("addresses").EnumerateArray());
        Assert.Equal(office, kept.GetProperty("id").GetGuid());
        Assert.Equal("Tech Park, Tower B", kept.GetProperty("line").GetString());
        Assert.Equal("29", updated.GetProperty("stateCode").GetString());
        Assert.Equal(JsonValueKind.Null, updated.GetProperty("taxNumber").ValueKind);
    }

    [Theory]
    [InlineData("name", "")]
    [InlineData("phone", "12")]
    [InlineData("phone", "98450abc12")]
    [InlineData("taxNumber", "12345")]
    [InlineData("email", "not-an-email")]
    [InlineData("stateCode", "99")]
    public async Task Invalid_customers_are_rejected_on_their_field(string field, string value)
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var body = new Dictionary<string, object?> { ["name"] = "Valid Name", ["phone"] = "9845012345", [field] = value };

        var problem = await AssertProblemAsync(await _api.PostAsync("/api/customers", body, owner.Token), HttpStatusCode.BadRequest, "validation.failed");
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), $"expected an error on {field}");
    }

    [Fact]
    public async Task Search_finds_by_part_of_the_phone_or_name_and_filters_by_tag()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        await _api.PostJsonAsync("/api/customers", new { name = "Ravi Kumar", phone = "9876500001", tags = new[] { "regular" } }, owner.Token);
        await _api.PostJsonAsync("/api/customers", new { name = "Priya Nair", phone = "9876500002", email = "priya@mail.test" }, owner.Token);
        await _api.PostJsonAsync("/api/customers", new { name = "Ravindra 100%", phone = "9123400003", tags = new[] { "regular", "vip" } }, owner.Token);

        async Task<List<string>> Names(string query) =>
            (await _api.GetJsonAsync($"/api/customers?{query}", owner.Token)).GetProperty("items").EnumerateArray()
                .Select(i => i.GetProperty("name").GetString()!).ToList();

        Assert.Equal(["Priya Nair", "Ravi Kumar"], await Names("search=98765"));
        Assert.Equal(["Ravi Kumar", "Ravindra 100%"], await Names("search=ravi"));
        Assert.Equal(["Ravindra 100%"], await Names("search=" + Uri.EscapeDataString("100%")));
        Assert.Equal(["Priya Nair"], await Names("search=PRIYA@MAIL"));
        Assert.Equal(["Ravi Kumar", "Ravindra 100%"], await Names("tag=regular"));
        Assert.Equal(["regular", "vip"], (await _api.GetJsonAsync("/api/customers/tags", owner.Token)).EnumerateArray().Select(t => t.GetString()));

        var page = await _api.GetJsonAsync("/api/customers?pageSize=2&page=2", owner.Token);
        Assert.Equal(3, page.GetProperty("total").GetInt32());
        Assert.Single(page.GetProperty("items").EnumerateArray());

        var lookup = await _api.GetJsonAsync("/api/customers/lookup?phone=" + Uri.EscapeDataString("098765 00002"), owner.Token);
        Assert.Equal("Priya Nair", lookup.GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await _api.GetAsync("/api/customers/lookup?phone=9000000000", owner.Token)).StatusCode);
    }

    [Fact]
    public async Task Credit_limit_needs_its_own_permission_and_shows_available_credit()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var id = (await _api.PostJsonAsync("/api/customers", new { name = "Khata Customer", phone = "9000011111" }, owner.Token)).GetProperty("id").GetGuid();
        var cashier = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Cashier"));
        var manager = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Manager"));

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.PutAsync($"/api/customers/{id}/credit-limit", new { creditLimit = 5000 }, cashier)).StatusCode);
        var limited = await _api.PutJsonAsync($"/api/customers/{id}/credit-limit", new { creditLimit = 5000 }, manager);
        Assert.Equal(5000m, limited.GetProperty("creditLimit").GetDecimal());
        Assert.Equal(5000m, limited.GetProperty("availableCredit").GetDecimal());

        var credit = await _api.GetJsonAsync($"/api/customers/{id}/credit", cashier);
        Assert.Equal(0m, credit.GetProperty("balance").GetDecimal());
        Assert.Equal(5000m, credit.GetProperty("available").GetDecimal());

        await AssertProblemAsync(await _api.PutAsync($"/api/customers/{id}/credit-limit", new { creditLimit = -1 }, owner.Token),
            HttpStatusCode.BadRequest, "validation.failed");
        var removed = await _api.PutJsonAsync($"/api/customers/{id}/credit-limit", new { creditLimit = (decimal?)null }, owner.Token);
        Assert.Equal(JsonValueKind.Null, removed.GetProperty("availableCredit").ValueKind);
    }

    [Fact]
    public async Task Delete_is_soft_frees_the_phone_and_customers_stay_inside_their_company()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var other = await _api.OnboardOwnerAsync(withLaundry: false);
        var id = (await _api.PostJsonAsync("/api/customers", new { name = "Temp", phone = "9000022222" }, owner.Token)).GetProperty("id").GetGuid();

        // Another company can use the same phone, and cannot see or touch this customer.
        await _api.PostJsonAsync("/api/customers", new { name = "Other company's", phone = "9000022222" }, other.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.GetAsync($"/api/customers/{id}", other.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.SendAsync(HttpMethod.Delete, $"/api/customers/{id}", null, other.Token)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _api.SendAsync(HttpMethod.Delete, $"/api/customers/{id}", null, owner.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.GetAsync($"/api/customers/{id}", owner.Token)).StatusCode);
        await _api.PostJsonAsync("/api/customers", new { name = "New Temp", phone = "9000022222" }, owner.Token);
    }

    [Fact]
    public async Task Staff_without_manage_permission_can_view_but_not_create()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var staff = await _api.StaffTokenAsync(owner, await _api.CreateStaffAsync(owner, "Staff"));

        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/customers", staff)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.PostAsync("/api/customers", new { name = "X", phone = "9000033333" }, staff)).StatusCode);
    }
}
