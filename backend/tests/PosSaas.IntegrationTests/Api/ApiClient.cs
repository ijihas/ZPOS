// Thin HTTP helpers for the API tests: bearer-token requests, the refresh cookie, problem-code assertions and the common
// "sign up → create company" setup.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PosSaas.IntegrationTests.Api;

/// <summary>An owner with a freshly created company (selected, head office) and its refresh token from the cookie.</summary>
public sealed record OwnerSession(string Email, Guid UserId, Guid CompanyId, Guid HeadOfficeId, string Token, string RefreshToken);

public sealed class ApiClient(HttpClient http)
{
    public const string Password = "Passw0rd!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public const string RefreshCookieName = "possaas_rt";

    public HttpClient Http => http;

    /// <summary>The refresh token from the last response that set the cookie ("" when it was cleared).</summary>
    public string? LastRefreshToken { get; private set; }

    public static string UniqueEmail(string prefix = "user") => $"{prefix}.{Guid.NewGuid():N}@tests.local";

    public static string UniqueName(string prefix) => $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    public Task<HttpResponseMessage> GetAsync(string url, string? token = null) => SendAsync(HttpMethod.Get, url, null, token);

    public Task<HttpResponseMessage> PostAsync(string url, object? body, string? token = null) => SendAsync(HttpMethod.Post, url, body, token);

    public Task<HttpResponseMessage> PutAsync(string url, object? body, string? token = null) => SendAsync(HttpMethod.Put, url, body, token);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body, string? token, string? refreshToken = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (refreshToken is not null) request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshToken}");
        var response = await http.SendAsync(request);
        if (RefreshCookieOf(response) is { } cookie) LastRefreshToken = cookie.Value;
        return response;
    }

    /// <summary>The refresh cookie a response set, with its attributes, or null when it set none.</summary>
    public static (string Value, string Header)? RefreshCookieOf(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var headers)) return null;
        var header = headers.FirstOrDefault(h => h.StartsWith(RefreshCookieName + "=", StringComparison.Ordinal));
        if (header is null) return null;
        var value = header[(RefreshCookieName.Length + 1)..].Split(';')[0];
        return (value, header);
    }

    public Task<HttpResponseMessage> RefreshAsync(string refreshToken) => SendAsync(HttpMethod.Post, "/api/auth/refresh", null, null, refreshToken);

    public Task<HttpResponseMessage> LogoutAsync(string refreshToken) => SendAsync(HttpMethod.Post, "/api/auth/logout", null, null, refreshToken);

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

    public static Dictionary<string, object?> SignupBody(string email, string? businessName = null) => new()
    {
        ["businessName"] = businessName ?? "Test Owner",
        ["email"] = email,
        ["phoneCountryCode"] = "+91",
        ["phone"] = "98450 12345",
        ["password"] = Password,
        ["confirmPassword"] = Password,
    };

    public async Task<JsonElement> SignupAsync(string email, string? businessName = null) =>
        await PostJsonAsync("/api/auth/signup", SignupBody(email, businessName));

    public async Task<JsonElement> LoginAsync(string login, string password = Password) =>
        await PostJsonAsync("/api/auth/login", new { login, password });

    public async Task<JsonElement> SelectCompanyAsync(string userToken, Guid companyId, Guid? branchId = null) =>
        await PostJsonAsync("/api/auth/select-company", new { companyId, branchId }, userToken);

    /// <summary>Sign up and create a company in India; the create call returns a session with it selected (head office).</summary>
    public async Task<OwnerSession> OnboardOwnerAsync(string? companyName = null, bool withLaundry = true)
    {
        var email = UniqueEmail("owner");
        var signup = await SignupAsync(email);
        var userToken = signup.GetProperty("accessToken").GetString()!;

        var created = await PostJsonAsync("/api/companies", new { name = companyName ?? UniqueName("Test Company"), country = "IN" }, userToken);
        var session = created.GetProperty("session");
        var owner = new OwnerSession(
            email,
            signup.GetProperty("userId").GetGuid(),
            created.GetProperty("company").GetProperty("id").GetGuid(),
            session.GetProperty("branchId").GetGuid(),
            session.GetProperty("accessToken").GetString()!,
            LastRefreshToken!);

        if (withLaundry) await ReadAsync(await PostAsync("/api/modules/laundry/enable", null, owner.Token));
        return owner;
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
