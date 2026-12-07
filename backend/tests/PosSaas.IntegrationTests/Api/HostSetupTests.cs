// Host-level behaviour that needs its own settings: login rate limiting, localized errors and the demo seed.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class HostSetupTests(ApiFixture fixture)
{
    [Fact]
    public async Task Login_is_rate_limited()
    {
        var factory = fixture.CreateFactory(new Dictionary<string, string?>
        {
            ["RateLimiting:Auth:PermitLimit"] = "3",
            ["RateLimiting:Auth:WindowSeconds"] = "300",
        });
        var api = new ApiClient(factory.CreateClient());
        var body = new { login = "nobody@tests.local", password = "whatever1" };

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.PostAsync("/api/auth/login", body)).StatusCode);
        }

        await AssertProblemAsync(await api.PostAsync("/api/auth/login", body), HttpStatusCode.TooManyRequests, "rate_limit.exceeded");
    }

    [Fact]
    public async Task Errors_are_localized_from_accept_language()
    {
        using var client = fixture.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { login = "nobody@tests.local", password = "whatever1" }),
        };
        request.Headers.AcceptLanguage.ParseAdd("ar");

        var response = await client.SendAsync(request);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("auth.invalid_credentials", problem.GetProperty("code").GetString());
        Assert.Contains(problem.GetProperty("title").GetString()!, c => c is >= '؀' and <= 'ۿ');
    }

    [Fact]
    public async Task Demo_seed_creates_fresh_mart_with_two_branches_laundry_and_staff()
    {
        var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Seed:DemoData"] = "true" });
        var api = new ApiClient(factory.CreateClient());

        var login = await api.LoginAsync("owner@freshmart.demo", ApiFixture.DemoPassword);
        var userToken = login.GetProperty("accessToken").GetString()!;
        var company = Assert.Single((await api.GetJsonAsync("/api/companies/mine", userToken)).EnumerateArray());
        Assert.Equal("Fresh Mart Trading", company.GetProperty("name").GetString());
        Assert.Equal("AED", company.GetProperty("currency").GetString());
        Assert.Equal("GCCVAT", company.GetProperty("taxMode").GetString());
        Assert.Equal(2, company.GetProperty("activeAppCount").GetInt32());
        Assert.Equal("Fresh Mart Trading", (await api.GetJsonAsync("/api/auth/me", userToken)).GetProperty("businessName").GetString());

        var token = (await api.SelectCompanyAsync(userToken, company.GetProperty("id").GetGuid())).GetProperty("accessToken").GetString();
        Assert.Equal(2, (await api.GetJsonAsync("/api/branches", token)).GetArrayLength());
        var staff = await api.GetJsonAsync("/api/staff", token);
        Assert.Equal(["Cashier", "Manager", "Owner", "Staff"], staff.EnumerateArray().Select(s => s.GetProperty("role").GetString()).Order());

        // Staff can sign in with a username instead of an email.
        Assert.Equal(HttpStatusCode.OK, (await api.PostAsync("/api/auth/login", new { login = "rahul.cashier", password = ApiFixture.DemoPassword })).StatusCode);
    }
}
