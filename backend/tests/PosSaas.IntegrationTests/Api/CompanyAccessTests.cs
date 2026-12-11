// Tenant isolation, plan limits (branches, users), permission checks, branch access and PIN lockout over HTTP.
using System.Net;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class CompanyAccessTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    [Fact]
    public async Task Owner_of_one_company_cannot_select_or_read_another_company()
    {
        var a = await _api.OnboardOwnerAsync();
        var b = await _api.OnboardOwnerAsync();
        var bUser = (await _api.LoginAsync(b.Email)).GetProperty("accessToken").GetString()!;

        await AssertProblemAsync(await _api.PostAsync("/api/auth/select-company", new { companyId = a.CompanyId }, bUser),
            HttpStatusCode.Forbidden, "auth.not_a_member");

        // Company A's branch is invisible from company B's token.
        var response = await _api.GetAsync($"/api/branches/{a.HeadOfficeId}", b.Token);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var bBranches = await _api.GetJsonAsync("/api/branches", b.Token);
        Assert.DoesNotContain(bBranches.EnumerateArray(), x => x.GetProperty("id").GetGuid() == a.HeadOfficeId);
    }

    [Fact]
    public async Task Trial_plan_allows_two_branches()
    {
        var owner = await _api.OnboardOwnerAsync();

        var second = await _api.PostJsonAsync("/api/branches", new { name = "Second" }, owner.Token);
        Assert.Equal("BR2", second.GetProperty("code").GetString());
        Assert.False(second.GetProperty("isHeadOffice").GetBoolean());

        var problem = await AssertProblemAsync(await _api.PostAsync("/api/branches", new { name = "Third" }, owner.Token),
            HttpStatusCode.Conflict, "plan.branch_limit");
        Assert.Equal(2, problem.GetProperty("args").GetProperty("max").GetInt32());
    }

    [Fact]
    public async Task Head_office_cannot_be_deleted_and_moving_it_keeps_exactly_one()
    {
        var owner = await _api.OnboardOwnerAsync();
        var second = await _api.PostJsonAsync("/api/branches", new { name = "Second" }, owner.Token);
        var secondId = second.GetProperty("id").GetGuid();

        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, $"/api/branches/{owner.HeadOfficeId}", null, owner.Token),
            HttpStatusCode.Conflict, "branch.head_office_delete");

        await _api.PostJsonAsync($"/api/branches/{secondId}/set-head-office", null, owner.Token);

        var heads = (await _api.GetJsonAsync("/api/branches", owner.Token)).EnumerateArray()
            .Where(b => b.GetProperty("isHeadOffice").GetBoolean()).Select(b => b.GetProperty("id").GetGuid());
        Assert.Equal([secondId], heads);
    }

    [Fact]
    public async Task Trial_plan_allows_five_users_including_the_owner()
    {
        var owner = await _api.OnboardOwnerAsync();
        for (var i = 0; i < 4; i++) await _api.CreateStaffAsync(owner, "Staff");

        var roleId = await _api.RoleIdAsync(owner.Token, "Staff");
        var response = await _api.PostAsync("/api/staff",
            new { fullName = "One Too Many", roleId, username = $"extra.{Guid.NewGuid():N}"[..20], pin = "1234", branchIds = new[] { owner.HeadOfficeId } },
            owner.Token);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "plan.user_limit");
    }

    [Fact]
    public async Task Cashier_cannot_manage_branches_staff_or_roles()
    {
        var owner = await _api.OnboardOwnerAsync();
        var cashier = await _api.CreateStaffAsync(owner, "Cashier");
        var token = await _api.StaffTokenAsync(owner, cashier);

        Assert.Equal(HttpStatusCode.Forbidden, (await _api.PostAsync("/api/branches", new { name = "Nope" }, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _api.GetAsync("/api/staff", token)).StatusCode);
        var roleId = await _api.RoleIdAsync(owner.Token, "Cashier");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await _api.PutAsync($"/api/roles/{roleId}/permissions", new { permissions = new[] { "branches.manage" } }, token)).StatusCode);

        var me = await _api.GetJsonAsync("/api/auth/me", token);
        var permissions = me.GetProperty("company").GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).ToList();
        Assert.Contains("laundry.order.create", permissions);
        Assert.DoesNotContain("branches.manage", permissions);
    }

    [Fact]
    public async Task Owner_can_grant_a_permission_to_a_role_but_cannot_edit_the_owner_role()
    {
        var owner = await _api.OnboardOwnerAsync();
        var cashierRole = await _api.RoleIdAsync(owner.Token, "Cashier");
        var ownerRole = await _api.RoleIdAsync(owner.Token, "Owner");

        var updated = await _api.PutJsonAsync($"/api/roles/{cashierRole}/permissions",
            new { permissions = new[] { "branches.manage", "laundry.order.create" } }, owner.Token);
        Assert.Equal(["branches.manage", "laundry.order.create"], updated.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()).Order());

        await AssertProblemAsync(await _api.PutAsync($"/api/roles/{ownerRole}/permissions", new { permissions = new[] { "branches.manage" } }, owner.Token),
            HttpStatusCode.Conflict, "role.owner_locked");
        await AssertProblemAsync(await _api.PutAsync($"/api/roles/{cashierRole}/permissions", new { permissions = new[] { "billing.manage" } }, owner.Token),
            HttpStatusCode.Conflict, "role.permission_owner_only");
    }

    [Fact]
    public async Task Staff_member_cannot_select_a_branch_they_are_not_assigned_to()
    {
        var owner = await _api.OnboardOwnerAsync();
        var second = (await _api.PostJsonAsync("/api/branches", new { name = "Second" }, owner.Token)).GetProperty("id").GetGuid();
        var cashier = await _api.CreateStaffAsync(owner, "Cashier", branchIds: [owner.HeadOfficeId]);
        var login = await _api.LoginAsync(cashier.GetProperty("username").GetString()!);
        var userToken = login.GetProperty("accessToken").GetString();

        await AssertProblemAsync(await _api.PostAsync("/api/auth/select-company", new { companyId = owner.CompanyId, branchId = second }, userToken),
            HttpStatusCode.Forbidden, "auth.branch_denied");

        var tokens = await _api.SelectCompanyAsync(userToken!, owner.CompanyId);
        Assert.Equal(owner.HeadOfficeId, tokens.GetProperty("branchId").GetGuid());
        Assert.False(tokens.GetProperty("allBranches").GetBoolean());
    }

    [Fact]
    public async Task Deactivated_staff_loses_access_on_the_next_request()
    {
        var owner = await _api.OnboardOwnerAsync();
        var cashier = await _api.CreateStaffAsync(owner, "Cashier");
        var token = await _api.StaffTokenAsync(owner, cashier);
        Assert.Equal(HttpStatusCode.OK, (await _api.GetAsync("/api/branches", token)).StatusCode);

        await _api.PostJsonAsync($"/api/staff/{cashier.GetProperty("membershipId").GetGuid()}/deactivate", null, owner.Token);

        await AssertProblemAsync(await _api.GetAsync("/api/branches", token), HttpStatusCode.Forbidden, "company.access_denied");
    }

    [Fact]
    public async Task Pin_locks_after_five_wrong_attempts_and_a_reset_unlocks_it()
    {
        var owner = await _api.OnboardOwnerAsync();
        var cashier = await _api.CreateStaffAsync(owner, "Cashier", pin: "2468");
        var userId = cashier.GetProperty("userId").GetGuid();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var problem = await AssertProblemAsync(await _api.PostAsync("/api/auth/pin-login", new { userId, pin = "0000" }, owner.Token),
                HttpStatusCode.Forbidden, "auth.pin_invalid");
            Assert.Equal(5 - attempt, problem.GetProperty("args").GetProperty("attemptsLeft").GetInt32());
        }

        await AssertProblemAsync(await _api.PostAsync("/api/auth/pin-login", new { userId, pin = "0000" }, owner.Token),
            HttpStatusCode.Forbidden, "auth.pin_locked");
        // The right PIN does not get through while locked.
        await AssertProblemAsync(await _api.PostAsync("/api/auth/pin-login", new { userId, pin = "2468" }, owner.Token),
            HttpStatusCode.Forbidden, "auth.pin_locked");

        var pinUsers = await _api.GetJsonAsync("/api/auth/pin-users", owner.Token);
        Assert.True(pinUsers.EnumerateArray().Single(u => u.GetProperty("userId").GetGuid() == userId).GetProperty("locked").GetBoolean());

        await _api.PutJsonAsync($"/api/staff/{cashier.GetProperty("membershipId").GetGuid()}/pin", new { pin = "1357" }, owner.Token);

        var tokens = await _api.PostJsonAsync("/api/auth/pin-login", new { userId, pin = "1357" }, owner.Token);
        Assert.Equal(userId, tokens.GetProperty("userId").GetGuid());
        Assert.Equal(owner.HeadOfficeId, tokens.GetProperty("branchId").GetGuid());
    }
}
