// Thin HTTP helpers for the API tests: bearer-token requests, problem-code assertions and the common
// "sign up → create company → select company" setup.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PosSaas.IntegrationTests.Api;

/// <summary>An owner with a freshly onboarded laundry company and a company-scoped token.</summary>
public sealed record OwnerSession(string Email, Guid UserId, Guid CompanyId, Guid HeadOfficeId, string Token, string RefreshToken);

public sealed class ApiClient(HttpClient http)
{
    public const string Password = "Passw0rd!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public HttpClient Http => http;

    public static string UniqueEmail(string prefix = "user") => $"{prefix}.{Guid.NewGuid():N}@tests.local";

    public static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    public Task<HttpResponseMessage> GetAsync(string url, string? token = null) => SendAsync(HttpMethod.Get, url, null, token);

    public Task<HttpResponseMessage> PostAsync(string url, object? body, string? token = null) => SendAsync(HttpMethod.Post, url, body, token);

    public Task<HttpResponseMessage> PutAsync(string url, object? body, string? token = null) => SendAsync(HttpMethod.Put, url, body, token);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body, string? token)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await http.SendAsync(request);
    }

    public async Task<JsonElement> GetJsonAsync(string url, string? token = null) => await ReadAsync(await GetAsync(url, token));

    public async Task<JsonElement> PostJsonAsync(string url, object? body, string? token = null) => await ReadAsync(await PostAsync(url, body, token));

    public async Task<JsonElement> PutJsonAsync(string url, object? body, string? token = null) => await ReadAsync(await PutAsync(url, body, token));

    /// <summary>Body of a successful response; fails the test with the problem body otherwise.</summary>
    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {response.RequestMessage?.RequestUri}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    /// <summary>Asserts the status and the problem's error code; returns the problem body.</summary>
    public static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == status, $"Expected {(int)status} {code}, got {(int)response.StatusCode}: {text}");
        var problem = JsonDocument.Parse(text).RootElement.Clone();
        Assert.Equal(code, problem.GetProperty("code").GetString());
        return problem;
    }

    public async Task<JsonElement> SignupAsync(string email, string? fullName = null) =>
        await PostJsonAsync("/api/auth/signup", new { fullName = fullName ?? "Test Owner", email, phone = "+91 90000 00000", password = Password });

    public async Task<JsonElement> LoginAsync(string login, string password = Password) =>
        await PostJsonAsync("/api/auth/login", new { login, password });

    public async Task<JsonElement> SelectCompanyAsync(string userToken, Guid companyId, Guid? branchId = null) =>
        await PostJsonAsync("/api/auth/select-company", new { companyId, branchId }, userToken);

    /// <summary>Sign up, onboard a laundry company in India and select it (head office).</summary>
    public async Task<OwnerSession> OnboardOwnerAsync(string? companyName = null)
    {
        var email = UniqueEmail("owner");
        var signup = await SignupAsync(email);
        var userToken = signup.GetProperty("accessToken").GetString()!;

        var company = await PostJsonAsync("/api/companies",
            new { name = companyName ?? UniqueName("Test Laundry"), businessType = "Laundry", country = "IN" }, userToken);
        var companyId = company.GetProperty("id").GetGuid();

        var tokens = await SelectCompanyAsync(userToken, companyId);
        return new OwnerSession(
            email,
            signup.GetProperty("userId").GetGuid(),
            companyId,
            tokens.GetProperty("branchId").GetGuid(),
            tokens.GetProperty("accessToken").GetString()!,
            tokens.GetProperty("refreshToken").GetString()!);
    }

    public async Task<Guid> RoleIdAsync(string token, string systemRole)
    {
        var roles = await GetJsonAsync("/api/roles", token);
        return roles.EnumerateArray().Single(r => r.GetProperty("systemRole").GetString() == systemRole).GetProperty("id").GetGuid();
    }

    /// <summary>Creates a username/password staff member with the given role, PIN and branches; returns the staff row.</summary>
    public async Task<JsonElement> CreateStaffAsync(
        OwnerSession owner, string systemRole, string? pin = null, Guid[]? branchIds = null, bool allBranches = false)
    {
        var username = $"staff.{Guid.NewGuid().ToString("N")[..10]}";
        return await PostJsonAsync("/api/staff", new
        {
            fullName = $"{systemRole} {username}",
            roleId = await RoleIdAsync(owner.Token, systemRole),
            username,
            password = Password,
            pin,
            allBranches,
            branchIds = branchIds ?? [owner.HeadOfficeId],
        }, owner.Token);
    }

    /// <summary>Logs a staff member in with username/password and selects the owner's company.</summary>
    public async Task<string> StaffTokenAsync(OwnerSession owner, JsonElement staff, Guid? branchId = null)
    {
        var login = await LoginAsync(staff.GetProperty("username").GetString()!);
        var tokens = await SelectCompanyAsync(login.GetProperty("accessToken").GetString()!, owner.CompanyId, branchId);
        return tokens.GetProperty("accessToken").GetString()!;
    }
}
