// Platform admin API: access control, search, suspend/reactivate, plan assignment and the audit trail they leave.
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Auditing;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.SharedKernel.Auditing;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class PlatformAdminTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    private async Task<string> AdminTokenAsync()
    {
        var login = await _api.LoginAsync(ApiFixture.AdminEmail, ApiFixture.AdminPassword);
        Assert.True(login.GetProperty("isPlatformAdmin").GetBoolean());
        return login.GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task Admin_endpoints_reject_company_owners()
    {
        var owner = await _api.OnboardOwnerAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/admin/stats", owner.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/admin/companies", owner.Token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.GetAsync("/api/admin/companies")).StatusCode);
    }

    [Fact]
    public async Task Admin_can_search_companies_and_read_stats()
    {
        var name = UniqueName("Searchable Laundry");
        var owner = await _api.OnboardOwnerAsync(name);
        var admin = await AdminTokenAsync();

        var page = await _api.GetJsonAsync($"/api/admin/companies?search={Uri.EscapeDataString(name[^8..])}", admin);
        var item = Assert.Single(page.GetProperty("items").EnumerateArray());
        Assert.Equal(owner.CompanyId, item.GetProperty("id").GetGuid());
        Assert.Equal(1, item.GetProperty("branchCount").GetInt32());
        Assert.Equal(["laundry"], item.GetProperty("activeModules").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal("trial", item.GetProperty("subscription").GetProperty("planKey").GetString());

        var stats = await _api.GetJsonAsync("/api/admin/stats", admin);
        Assert.True(stats.GetProperty("companies").GetInt32() >= 1);
        Assert.True(stats.GetProperty("activeUsers").GetInt32() >= 1);
    }

    [Fact]
    public async Task Suspending_a_company_locks_its_members_out_until_reactivated()
    {
        var owner = await _api.OnboardOwnerAsync();
        var admin = await AdminTokenAsync();

        await AssertProblemAsync(await _api.PostAsync($"/api/admin/companies/{owner.CompanyId}/suspend", new { reason = "" }, admin),
            HttpStatusCode.BadRequest, "validation.failed");

        var suspended = await _api.PostJsonAsync($"/api/admin/companies/{owner.CompanyId}/suspend", new { reason = "Unpaid invoice" }, admin);
        Assert.Equal("Suspended", suspended.GetProperty("status").GetString());

        // The token is still valid, but the tenant middleware re-checks the company on every request.
        await AssertProblemAsync(await _api.GetAsync("/api/branches", owner.Token), HttpStatusCode.Forbidden, "company.access_denied");
        await AssertProblemAsync(await _api.PostAsync("/api/auth/refresh", new { refreshToken = owner.RefreshToken }),
            HttpStatusCode.Forbidden, "auth.not_a_member");

        await _api.PostJsonAsync($"/api/admin/companies/{owner.CompanyId}/reactivate", null, admin);

        var userToken = (await _api.LoginAsync(owner.Email)).GetProperty("accessToken").GetString()!;
        var tokens = await _api.SelectCompanyAsync(userToken, owner.CompanyId);
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/branches", tokens.GetProperty("accessToken").GetString())).StatusCode);

        var actions = await AuditActionsAsync(owner.CompanyId);
        Assert.Contains(AuditActions.CompanySuspended, actions);
        Assert.Contains(AuditActions.CompanyReactivated, actions);
    }

    [Fact]
    public async Task Assigning_a_plan_changes_the_company_limits()
    {
        var owner = await _api.OnboardOwnerAsync();
        var admin = await AdminTokenAsync();

        var plans = await _api.GetJsonAsync("/api/admin/plans", admin);
        Assert.Equal(["trial", "starter", "professional"], plans.EnumerateArray().Select(p => p.GetProperty("key").GetString()));

        await _api.PutJsonAsync($"/api/admin/companies/{owner.CompanyId}/subscription", new { planKey = "professional", status = "Active" }, admin);

        var current = await _api.GetJsonAsync("/api/subscription", owner.Token);
        Assert.Equal("professional", current.GetProperty("subscription").GetProperty("planKey").GetString());
        Assert.Equal("Active", current.GetProperty("subscription").GetProperty("status").GetString());
        Assert.Equal(5, current.GetProperty("plan").GetProperty("maxBranches").GetInt32());

        // Professional allows more than the trial's two branches.
        await _api.PostJsonAsync("/api/branches", new { name = "Second" }, owner.Token);
        await _api.PostJsonAsync("/api/branches", new { name = "Third" }, owner.Token);

        Assert.Contains(AuditActions.PlanChanged, await AuditActionsAsync(owner.CompanyId));
    }

    [Fact]
    public async Task Unknown_plan_is_rejected()
    {
        var owner = await _api.OnboardOwnerAsync();
        var admin = await AdminTokenAsync();

        var response = await _api.PutAsync($"/api/admin/companies/{owner.CompanyId}/subscription", new { planKey = "gold", status = "Active" }, admin);

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "plan.not_found");
    }

    private async Task<List<string>> AuditActionsAsync(Guid companyId)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().SetCompany(companyId, branchId: null);
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<AuditLogEntry>().Select(e => e.Action).ToListAsync();
    }
}
