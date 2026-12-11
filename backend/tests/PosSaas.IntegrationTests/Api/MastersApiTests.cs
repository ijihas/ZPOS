// Masters behind the Master screens: categories with a parent and status, and stock locations (code, branch, type).
using System.Net;
using static PosSaas.IntegrationTests.Api.ApiClient;

namespace PosSaas.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class MastersApiTests(ApiFixture fixture)
{
    private readonly ApiClient _api = new(fixture.CreateClient());

    [Fact]
    public async Task Categories_have_a_parent_and_a_status_and_cannot_loop()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var food = (await _api.PostJsonAsync("/api/inventory/categories", new { name = UniqueName("Food") }, owner.Token)).GetProperty("id").GetGuid();
        var dairy = await _api.PostJsonAsync("/api/inventory/categories", new { name = UniqueName("Dairy"), parentId = food, isActive = false }, owner.Token);
        Assert.Equal(food, dairy.GetProperty("parentId").GetGuid());
        Assert.False(dairy.GetProperty("isActive").GetBoolean());
        var dairyId = dairy.GetProperty("id").GetGuid();

        var listed = (await _api.GetJsonAsync("/api/inventory/categories", owner.Token)).EnumerateArray().Single(c => c.GetProperty("id").GetGuid() == dairyId);
        Assert.StartsWith("Food", listed.GetProperty("parentName").GetString());

        // Food under Dairy would make a loop; a category cannot be its own parent either.
        var loop = await _api.PutAsync($"/api/inventory/categories/{food}", new { name = UniqueName("Food"), parentId = dairyId }, owner.Token);
        Assert.Equal(HttpStatusCode.BadRequest, loop.StatusCode);
        var self = await _api.PutAsync($"/api/inventory/categories/{food}", new { name = UniqueName("Food"), parentId = food }, owner.Token);
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);

        // A parent with sub-categories is not deleted.
        await AssertProblemAsync(await _api.SendAsync(HttpMethod.Delete, $"/api/inventory/categories/{food}", null, owner.Token), HttpStatusCode.Conflict, "category.has_children");
    }

    [Fact]
    public async Task Stock_locations_get_codes_belong_to_a_branch_and_are_unique_per_branch()
    {
        var owner = await _api.OnboardOwnerAsync(withLaundry: false);
        var first = await _api.PostJsonAsync("/api/inventory/stock-locations", new { name = "Main store", branchId = owner.HeadOfficeId }, owner.Token);
        Assert.Equal("LOC-001", first.GetProperty("code").GetString());
        Assert.Equal("Store", first.GetProperty("type").GetString());
        var second = await _api.PostJsonAsync("/api/inventory/stock-locations", new { name = "Back warehouse", branchId = owner.HeadOfficeId, type = "Warehouse" }, owner.Token);
        Assert.Equal("LOC-002", second.GetProperty("code").GetString());

        await AssertProblemAsync(await _api.PostAsync("/api/inventory/stock-locations", new { name = "main STORE", branchId = owner.HeadOfficeId }, owner.Token),
            HttpStatusCode.Conflict, "stock_location.name_taken");
        Assert.Equal(HttpStatusCode.BadRequest,
            (await _api.PostAsync("/api/inventory/stock-locations", new { name = "Nowhere", branchId = Guid.NewGuid() }, owner.Token)).StatusCode);

        var updated = await _api.PutJsonAsync($"/api/inventory/stock-locations/{second.GetProperty("id").GetGuid()}",
            new { name = "Back warehouse", branchId = owner.HeadOfficeId, type = "Warehouse", isActive = false }, owner.Token);
        Assert.Equal("LOC-002", updated.GetProperty("code").GetString());
        Assert.False(updated.GetProperty("isActive").GetBoolean());

        var listed = await _api.GetJsonAsync("/api/inventory/stock-locations", owner.Token);
        Assert.Equal(2, listed.GetArrayLength());
        Assert.All(listed.EnumerateArray(), l => Assert.Equal("Head office", l.GetProperty("branchName").GetString()));

        // Another company sees none of them.
        var other = await _api.OnboardOwnerAsync(withLaundry: false);
        Assert.Equal(0, (await _api.GetJsonAsync("/api/inventory/stock-locations", other.Token)).GetArrayLength());
    }
}
