// Sign-up (v2 fields and rules) → create company, the refresh cookie, rotation with reuse detection, logout and login errors.
using System.Net;
using System.Text.Json;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class AuthAndOnboardingTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    [Fact]
    public async Task Signup_creates_only_the_account_signs_it_in_and_it_has_no_company()
    {
        var email = UniqueEmail();
        var body = SignupBody(email, "Fresh Mart Trading");
        body["phoneCountryCode"] = "+971";
        body["phone"] = "050 123 4567";
        body["whatsAppSameAsPhone"] = true;
        body["referralCode"] = "fresh2026";

        var response = await _api.PostAsync("/api/auth/signup", body);
        var signup = await ReadAsync(response);

        // Logged in at once: an access token in the body, the refresh token only in an httpOnly cookie.
        Assert.False(signup.TryGetProperty("refreshToken", out _));
        Assert.Equal(JsonValueKind.Null, signup.GetProperty("companyId").ValueKind);
        var cookie = RefreshCookieOf(response)!.Value.Header.ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("path=/api/auth", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("expires=", cookie);

        var token = signup.GetProperty("accessToken").GetString();
        var me = await _api.GetJsonAsync("/api/auth/me", token);
        Assert.Equal("Fresh Mart Trading", me.GetProperty("businessName").GetString());
        Assert.Equal("+971", me.GetProperty("phoneCountryCode").GetString());
        Assert.Equal("501234567", me.GetProperty("phone").GetString());
        Assert.Equal("501234567", me.GetProperty("whatsAppNumber").GetString());
        Assert.False(me.GetProperty("emailVerified").GetBoolean());
        Assert.Equal(0, me.GetProperty("companyCount").GetInt32());
        Assert.Empty((await _api.GetJsonAsync("/api/companies/mine", token)).EnumerateArray());

        // Without a company the launcher still lists the apps, none enabled, Inventory & Accounts first.
        var catalogue = (await _api.GetJsonAsync("/api/modules/catalogue", token)).EnumerateArray().ToList();
        Assert.Equal(8, catalogue.Count);
        Assert.Equal("inventory-accounts", catalogue[0].GetProperty("key").GetString());
        Assert.True(catalogue[0].GetProperty("isAlwaysOn").GetBoolean());
        Assert.All(catalogue, m => Assert.Equal("NotEnabled", m.GetProperty("status").GetString()));
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.GetAsync("/api/modules/catalogue")).StatusCode);
    }

    [Theory]
    [InlineData("password", "pass", "validation.password_too_short")]
    [InlineData("password", "passw0rd!", "validation.password_uppercase")]
    [InlineData("password", "PASSW0RD!", "validation.password_lowercase")]
    [InlineData("password", "Password!", "validation.password_digit")]
    [InlineData("password", "Passw0rdx", "validation.password_special")]
    [InlineData("confirmPassword", "Different1!", "validation.password_mismatch")]
    [InlineData("phone", "12345", "validation.phone")]
    [InlineData("phoneCountryCode", "+1", "validation.unsupported_country")]
    [InlineData("referralCode", "AB-1", "validation.referral_code")]
    [InlineData("businessName", "", "validation.required")]
    [InlineData("email", "not-an-email", "validation.email")]
    public async Task Signup_rejects_each_broken_rule_on_its_field(string field, string value, string code)
    {
        var body = SignupBody(UniqueEmail());
        body[field] = value;
        if (field == "password") body["confirmPassword"] = value;

        var problem = await AssertProblemAsync(await _api.PostAsync("/api/auth/signup", body), HttpStatusCode.BadRequest, "validation.failed");

        Assert.Contains(code, problem.GetProperty("fieldCodes").GetProperty(field).EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public async Task Separate_whatsapp_number_is_validated_for_its_own_country()
    {
        var body = SignupBody(UniqueEmail());
        body["whatsAppSameAsPhone"] = false;
        body["whatsAppCountryCode"] = "+973";
        body["whatsAppNumber"] = "98450 12345";

        var problem = await AssertProblemAsync(await _api.PostAsync("/api/auth/signup", body), HttpStatusCode.BadRequest, "validation.failed");
        Assert.True(problem.GetProperty("fieldCodes").TryGetProperty("whatsAppNumber", out _));

        body["whatsAppNumber"] = "3600 1234";
        var signup = await ReadAsync(await _api.PostAsync("/api/auth/signup", body));
        var me = await _api.GetJsonAsync("/api/auth/me", signup.GetProperty("accessToken").GetString());
        Assert.Equal("+973", me.GetProperty("whatsAppCountryCode").GetString());
        Assert.Equal("36001234", me.GetProperty("whatsAppNumber").GetString());
    }

    [Fact]
    public async Task Signup_with_a_taken_email_is_rejected_case_insensitively()
    {
        var email = UniqueEmail();
        await _api.SignupAsync(email);

        var response = await _api.PostAsync("/api/auth/signup", SignupBody(email.ToUpperInvariant(), "Again"));

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "auth.email_taken");
    }

    [Fact]
    public async Task Creating_a_company_adds_head_office_roles_trial_inventory_and_accounts_and_selects_it()
    {
        var signup = await _api.SignupAsync(UniqueEmail());
        var userToken = signup.GetProperty("accessToken").GetString();

        var response = await _api.PostAsync("/api/companies",
            new { name = "Fresh Test Mart", country = "BH", industry = "supermarket", address = "Road 1, Manama", taxRegistrationNo = "200000000000003" },
            userToken);
        var created = await ReadAsync(response);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(RefreshCookieOf(response));

        var company = created.GetProperty("company");
        Assert.StartsWith("FTM-", company.GetProperty("code").GetString());
        Assert.Equal("BHD", company.GetProperty("currency").GetString());
        Assert.Equal("Asia/Bahrain", company.GetProperty("timezone").GetString());
        Assert.Equal("GCCVAT", company.GetProperty("taxMode").GetString());
        Assert.Equal("supermarket", company.GetProperty("industry").GetString());
        Assert.Equal("Road 1, Manama", company.GetProperty("address").GetString());
        Assert.Equal("Trial", company.GetProperty("subscription").GetProperty("status").GetString());
        Assert.Equal(14, company.GetProperty("subscription").GetProperty("daysLeft").GetInt32());
        Assert.Equal(1, company.GetProperty("activeAppCount").GetInt32());

        // The response carries a session already inside the new company, at its head office.
        var session = created.GetProperty("session");
        var token = session.GetProperty("accessToken").GetString();
        Assert.Equal(company.GetProperty("id").GetGuid(), session.GetProperty("companyId").GetGuid());
        var branch = Assert.Single((await _api.GetJsonAsync("/api/branches", token)).EnumerateArray());
        Assert.True(branch.GetProperty("isHeadOffice").GetBoolean());
        Assert.Equal(branch.GetProperty("id").GetGuid(), session.GetProperty("branchId").GetGuid());
        Assert.Equal("BR1", branch.GetProperty("code").GetString());

        var me = (await _api.GetJsonAsync("/api/auth/me", token)).GetProperty("company");
        Assert.Equal("Owner", me.GetProperty("role").GetString());
        Assert.Equal(["*"], me.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));

        var roles = (await _api.GetJsonAsync("/api/roles", token)).EnumerateArray().Select(r => r.GetProperty("systemRole").GetString());
        Assert.Equal(["Cashier", "Manager", "Owner", "Staff", "Waiter"], roles.Order());

        var modules = (await _api.GetJsonAsync("/api/modules", token)).EnumerateArray().ToList();
        var inventory = modules.Single(m => m.GetProperty("key").GetString() == "inventory-accounts");
        Assert.Equal("Active", inventory.GetProperty("status").GetString());
        Assert.True(inventory.GetProperty("isAlwaysOn").GetBoolean());
        Assert.Equal("NotEnabled", modules.Single(m => m.GetProperty("key").GetString() == "laundry").GetProperty("status").GetString());
    }

    [Fact]
    public async Task Inventory_and_accounts_cannot_be_disabled_and_laundry_is_set_up_later()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);

        await AssertProblemAsync(await _api.PostAsync("/api/modules/inventory-accounts/disable", null, owner.Token),
            HttpStatusCode.Conflict, "module.always_on");

        await ReadAsync(await _api.PostAsync("/api/modules/laundry/enable", null, owner.Token));
        var laundry = (await _api.GetJsonAsync("/api/modules", owner.Token)).EnumerateArray().Single(m => m.GetProperty("key").GetString() == "laundry");
        Assert.Equal("Active", laundry.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Company_needs_a_supported_country_and_a_known_industry()
    {
        var token = (await _api.SignupAsync(UniqueEmail())).GetProperty("accessToken").GetString();

        var problem = await AssertProblemAsync(await _api.PostAsync("/api/companies", new { name = "X", country = "US", industry = "rockets" }, token),
            HttpStatusCode.BadRequest, "validation.failed");

        var fields = problem.GetProperty("fieldCodes");
        Assert.True(fields.TryGetProperty("country", out _));
        Assert.True(fields.TryGetProperty("industry", out _));
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        var email = UniqueEmail();
        await _api.SignupAsync(email);

        var response = await _api.PostAsync("/api/auth/login", new { login = email, password = "not-the-password" });

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "auth.invalid_credentials");
    }

    [Fact]
    public async Task Without_remember_me_the_refresh_cookie_ends_with_the_browser_session_and_stays_so_after_rotation()
    {
        var email = UniqueEmail();
        await _api.SignupAsync(email);

        var login = await _api.PostAsync("/api/auth/login", new { login = email, password = Password, rememberMe = false });
        await ReadAsync(login);
        Assert.DoesNotContain("expires=", RefreshCookieOf(login)!.Value.Header.ToLowerInvariant());

        var refreshed = await _api.RefreshAsync(_api.LastRefreshToken!);
        await ReadAsync(refreshed);
        Assert.DoesNotContain("expires=", RefreshCookieOf(refreshed)!.Value.Header.ToLowerInvariant());
    }

    [Fact]
    public async Task Refresh_rotates_the_cookie_and_reuse_revokes_the_whole_family()
    {
        var owner = await _api.OnboardOwnerAsync();

        var rotated = await ReadAsync(await _api.RefreshAsync(owner.RefreshToken));
        var second = _api.LastRefreshToken!;
        Assert.NotEqual(owner.RefreshToken, second);
        Assert.Equal(owner.CompanyId, rotated.GetProperty("companyId").GetGuid());

        // Replaying the old token is treated as theft: it fails, clears the cookie, and the newer token dies with it.
        await AssertProblemAsync(await _api.RefreshAsync(owner.RefreshToken), HttpStatusCode.Unauthorized, "auth.refresh_reused");
        Assert.Equal("", _api.LastRefreshToken);
        await AssertProblemAsync(await _api.RefreshAsync(second), HttpStatusCode.Unauthorized, "auth.refresh_invalid");
    }

    [Fact]
    public async Task Refresh_without_a_cookie_is_rejected()
    {
        await AssertProblemAsync(await _api.PostAsync("/api/auth/refresh", null), HttpStatusCode.Unauthorized, "auth.refresh_invalid");
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token_and_clears_the_cookie()
    {
        await _api.SignupAsync(UniqueEmail());
        var refresh = _api.LastRefreshToken!;

        var logout = await _api.LogoutAsync(refresh);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal("", _api.LastRefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.RefreshAsync(refresh)).StatusCode);
    }

    [Fact]
    public async Task Selecting_a_company_replaces_the_devices_session()
    {
        var owner = await _api.OnboardOwnerAsync();
        var login = await ReadAsync(await _api.PostAsync("/api/auth/login", new { login = owner.Email, password = Password }));
        var userRefresh = _api.LastRefreshToken!;

        await ReadAsync(await _api.SendAsync(HttpMethod.Post, "/api/auth/select-company", new { companyId = owner.CompanyId },
            login.GetProperty("accessToken").GetString(), userRefresh));

        Assert.NotEqual(userRefresh, _api.LastRefreshToken);
        await AssertProblemAsync(await _api.RefreshAsync(userRefresh), HttpStatusCode.Unauthorized, "auth.refresh_invalid");
    }

    [Fact]
    public async Task Forgot_password_accepts_any_well_formed_email_without_revealing_accounts()
    {
        var email = UniqueEmail();
        await _api.SignupAsync(email);

        Assert.Equal(HttpStatusCode.Accepted, (await _api.PostAsync("/api/auth/forgot-password", new { email })).StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, (await _api.PostAsync("/api/auth/forgot-password", new { email = UniqueEmail() })).StatusCode);
        await AssertProblemAsync(await _api.PostAsync("/api/auth/forgot-password", new { email = "not-an-email" }),
            HttpStatusCode.BadRequest, "validation.failed");
    }

    [Fact]
    public async Task Access_token_lives_fifteen_minutes_and_the_refresh_token_thirty_days()
    {
        var signup = await _api.SignupAsync(UniqueEmail());

        var expiresAt = signup.GetProperty("accessTokenExpiresAt").GetDateTime();
        var refreshExpiresAt = signup.GetProperty("refreshTokenExpiresAt").GetDateTime();

        Assert.InRange(expiresAt - DateTime.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15.5));
        Assert.InRange(refreshExpiresAt - DateTime.UtcNow, TimeSpan.FromDays(29.9), TimeSpan.FromDays(30.1));
    }
}
