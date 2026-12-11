using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Accounting.Application;
using PosSaas.Accounting.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Tenancy.Domain;

namespace PosSaas.IntegrationTests;

public class AccountingIntegrationTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Group_creation_generates_a_unique_code_and_inherits_parent_classification()
    {
        var company = await CreateCompanyAsync();
        await using var scope = fixture.ScopeFor(company);
        var service = scope.ServiceProvider.GetRequiredService<ILedgerAccountService>();
        var groups = Flatten(await service.GetGroupsAsync(includeInactive: false, CancellationToken.None));
        var assetRoot = groups.Single(group => group.Code == "ASSET");

        var group = await service.CreateGroupAsync(
            new CreateAccountGroupRequest(
                "", "Test Group", assetRoot.Id, AccountClassification.Income,
                true, "", 2, 1),
            CancellationToken.None);

        Assert.StartsWith("ASSET_TEST_GROUP_", group.Code, StringComparison.Ordinal);
        Assert.Equal(AccountClassification.Asset, group.Classification);
        Assert.Equal("Debit", group.NormalBalance);
        await Assert.ThrowsAsync<AccountingConflictException>(() => service.CreateGroupAsync(
            new CreateAccountGroupRequest(
                "", " test group ", assetRoot.Id, AccountClassification.Asset,
                true, "", 2, 1),
            CancellationToken.None));
    }

    [Fact]
    public async Task Group_updates_reject_circular_parent_relationships()
    {
        var company = await CreateCompanyAsync();
        await using var scope = fixture.ScopeFor(company);
        var service = scope.ServiceProvider.GetRequiredService<ILedgerAccountService>();
        var groups = Flatten(await service.GetGroupsAsync(includeInactive: false, CancellationToken.None));
        var assetRoot = groups.Single(group => group.Code == "ASSET");
        var parent = await service.CreateGroupAsync(
            new CreateAccountGroupRequest("", "Parent Group", assetRoot.Id, AccountClassification.Asset, true, "", 2, 1),
            CancellationToken.None);
        var child = await service.CreateGroupAsync(
            new CreateAccountGroupRequest("", "Child Group", parent.Id, AccountClassification.Asset, true, "", 2, 1),
            CancellationToken.None);

        await Assert.ThrowsAsync<AccountingValidationException>(() => service.UpdateGroupAsync(
            parent.Id,
            new UpdateAccountGroupRequest(
                parent.Name, child.Id, AccountClassification.Asset, parent.AllowsPosting,
                true, parent.CodePrefix, parent.LedgerNumberWidth, parent.LedgerNumberStep),
            CancellationToken.None));
    }

    [Fact]
    public async Task Cash_and_payment_ledgers_are_seeded_and_code_generation_is_company_scoped()
    {
        var companyA = await CreateCompanyAsync();
        var companyB = await CreateCompanyAsync();

        await using var scopeA = fixture.ScopeFor(companyA);
        var serviceA = scopeA.ServiceProvider.GetRequiredService<ILedgerAccountService>();
        var groupsA = await serviceA.GetGroupsAsync(includeInactive: false, CancellationToken.None);
        var cashGroupA = Flatten(groupsA).Single(group => group.Code == "CASH_BANK");
        var seededAccounts = await serviceA.GetAccountsAsync(
            null, cashGroupA.Id, AccountClassification.Asset, true, 1, 10, CancellationToken.None);

        Assert.Contains(seededAccounts.Items, account => account.Name == "Cash");
        Assert.Contains(seededAccounts.Items, account => account.Name == "Credit");
        Assert.Contains(seededAccounts.Items, account => account.Name == "BenefitPay");
        Assert.Contains(seededAccounts.Items, account => account.Name == "Google Pay");
        Assert.Equal("1004", (await serviceA.GetNextCodeAsync(cashGroupA.Id, CancellationToken.None)).Code);

        var created = await serviceA.CreateAccountAsync(
            new CreateLedgerAccountRequest(null, "Petty Cash", cashGroupA.Id, true, null),
            CancellationToken.None);
        Assert.Equal("1004", created.Code);
        await Assert.ThrowsAsync<AccountingConflictException>(() => serviceA.CreateAccountAsync(
            new CreateLedgerAccountRequest("1004", "Duplicate Code", cashGroupA.Id, true, null),
            CancellationToken.None));

        await using var scopeB = fixture.ScopeFor(companyB);
        var serviceB = scopeB.ServiceProvider.GetRequiredService<ILedgerAccountService>();
        var groupsB = await serviceB.GetGroupsAsync(includeInactive: false, CancellationToken.None);
        var cashGroupB = Flatten(groupsB).Single(group => group.Code == "CASH_BANK");
        var accountsB = await serviceB.GetAccountsAsync(
            null, cashGroupB.Id, AccountClassification.Asset, true, 1, 10, CancellationToken.None);

        Assert.DoesNotContain(accountsB.Items, account => account.Name == "Petty Cash");
        Assert.Equal("1004", (await serviceB.GetNextCodeAsync(cashGroupB.Id, CancellationToken.None)).Code);
    }

    private async Task<Guid> CreateCompanyAsync()
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var company = new Company
        {
            Name = "Accounting Test",
            Code = $"AC-{Guid.NewGuid():N}"[..11],
        };
        db.Add(company);
        await db.SaveChangesAsync();
        return company.Id;
    }

    private static IEnumerable<AccountGroupResponse> Flatten(IEnumerable<AccountGroupResponse> groups) =>
        groups.SelectMany(group => new[] { group }.Concat(Flatten(group.Children)));
}
