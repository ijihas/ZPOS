// HTTP pipeline through the real host: /health, problem-details errors and coming-soon module pings.
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace PosSaas.IntegrationTests;

public class ApiPipelineTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private HttpClient CreateClient() => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Db", fixture.ConnectionString))
        .CreateClient();

    [Fact]
    public async Task Health_reports_healthy_with_a_database_check()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", body.GetProperty("status").GetString());
        var check = Assert.Single(body.GetProperty("checks").EnumerateArray());
        Assert.Equal("database", check.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details_with_trace_id()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(404, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Company_endpoints_without_a_token_return_401_problem_details()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/modules");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("supermarket")]
    [InlineData("restaurant")]
    [InlineData("gym")]
    [InlineData("waiter")]
    [InlineData("van-sales")]
    [InlineData("crm")]
    public async Task Coming_soon_modules_only_answer_ping(string key)
    {
        using var client = CreateClient();

        var ping = await client.GetFromJsonAsync<JsonElement>($"/api/{key}/ping");

        Assert.Equal(key, ping.GetProperty("module").GetString());
        Assert.Equal("ComingSoon", ping.GetProperty("availability").GetString());
    }
}
