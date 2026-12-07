// Signup → onboarding → company selection, refresh-token rotation with reuse detection, logout and login errors.
using System.Net;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class AuthAndOnboardingTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    [Fact]
    public async Task Onboarding_creates_company_head_office_roles_trial_and_laundry_app()
    {
        var owner = await _api.OnboardOwnerAsync("Fresh Test Laundry");

        var me = await _api.GetJsonAsync("/api/auth/me", owner.Token);
        var company = me.GetProperty("company");
        Assert.Equal(owner.CompanyId, company.GetProperty("id").GetGuid());
        Assert.Equal("Owner", company.GetProperty("role").GetString());
        Assert.StartsWith("FTL-", company.GetProperty("code").GetString());
        Assert.True(company.GetProperty("allBranches").GetBoolean());
        Assert.Equal(["*"], company.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));

        var mine = Assert.Single((await _api.GetJsonAsync("/api/companies/mine", owner.Token)).EnumerateArray());
        Assert.Equal("INR", mine.GetProperty("currency").GetString());
        Assert.Equal("Asia/Kolkata", mine.GetProperty("timezone").GetString());
        Assert.Equal("IndiaGST", mine.GetProperty("taxMode").GetString());
        Assert.Equal("Trial", mine.GetProperty("subscription").GetProperty("status").GetString());

        var branch = Assert.Single((await _api.GetJsonAsync("/api/branches", owner.Token)).EnumerateArray());
        Assert.True(branch.GetProperty("isHeadOffice").GetBoolean());
        Assert.Equal("BR1", branch.GetProperty("code").GetString());
        Assert.Equal(owner.HeadOfficeId, branch.GetProperty("id").GetGuid());

        var roles = (await _api.GetJsonAsync("/api/roles", owner.Token)).EnumerateArray().Select(r => r.GetProperty("systemRole").GetString());
        Assert.Equal(["Cashier", "Manager", "Owner", "Staff", "Waiter"], roles.Order());

        var modules = await _api.GetJsonAsync("/api/modules", owner.Token);
        var laundry = modules.EnumerateArray().Single(m => m.GetProperty("key").GetString() == "laundry");
        Assert.Equal("Active", laundry.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Business_types_without_an_app_are_rejected_as_coming_soon()
    {
        var signup = await _api.SignupAsync(UniqueEmail());

        var response = await _api.PostAsync("/api/companies",
            new { name = "Corner Gym", businessType = "Gym", country = "AE" }, signup.GetProperty("accessToken").GetString());

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "company.business_type_coming_soon");
    }

    [Fact]
    public async Task Signup_with_a_taken_email_is_rejected()
    {
        var email = UniqueEmail();
        await _api.SignupAsync(email);

        var response = await _api.PostAsync("/api/auth/signup", new { fullName = "Again", email, phone = "1", password = Password });

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "auth.email_taken");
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
    public async Task Refresh_rotates_the_token_and_reuse_revokes_the_whole_family()
    {
        var owner = await _api.OnboardOwnerAsync();

        var rotated = await _api.PostJsonAsync("/api/auth/refresh", new { refreshToken = owner.RefreshToken });
        var second = rotated.GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(owner.RefreshToken, second);
        Assert.Equal(owner.CompanyId, rotated.GetProperty("companyId").GetGuid());

        // Replaying the old token is treated as theft: it fails and the newer token dies with it.
        await AssertProblemAsync(await _api.PostAsync("/api/auth/refresh", new { refreshToken = owner.RefreshToken }),
            HttpStatusCode.Unauthorized, "auth.refresh_reused");
        await AssertProblemAsync(await _api.PostAsync("/api/auth/refresh", new { refreshToken = second }),
            HttpStatusCode.Unauthorized, "auth.refresh_invalid");
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var email = UniqueEmail();
        var signup = await _api.SignupAsync(email);
        var refresh = signup.GetProperty("refreshToken").GetString();

        var logout = await _api.PostAsync("/api/auth/logout", new { refreshToken = refresh });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var response = await _api.PostAsync("/api/auth/refresh", new { refreshToken = refresh });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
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
    public async Task Access_token_lives_fifteen_minutes()
    {
        var signup = await _api.SignupAsync(UniqueEmail());

        var expiresAt = signup.GetProperty("accessTokenExpiresAt").GetDateTime();
        var refreshExpiresAt = signup.GetProperty("refreshTokenExpiresAt").GetDateTime();

        Assert.InRange(expiresAt - DateTime.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15.5));
        Assert.InRange(refreshExpiresAt - DateTime.UtcNow, TimeSpan.FromDays(29.9), TimeSpan.FromDays(30.1));
    }
}
