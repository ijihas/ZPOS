using PosSaas.Accounting.Application;
using PosSaas.Accounting.Domain;

namespace PosSaas.UnitTests;

public class AccountingRulesTests
{
    [Fact]
    public void New_account_groups_require_a_classified_parent_but_root_groups_remain_editable()
    {
        var noParent = AccountingRules.ValidateCreateGroup(
            new CreateAccountGroupRequest("", "New Group", null, AccountClassification.Asset, true, "", 2, 1));
        var child = AccountingRules.ValidateCreateGroup(
            new CreateAccountGroupRequest("", "New Group", Guid.CreateVersion7(), AccountClassification.Asset, true, "", 2, 1));
        var rootUpdate = AccountingRules.ValidateUpdateGroup(
            new UpdateAccountGroupRequest("Assets", null, AccountClassification.Asset, false, true, "", 2, 1));

        Assert.Contains("parentGroupId", noParent.Keys);
        Assert.DoesNotContain("code", child.Keys);
        Assert.DoesNotContain("parentGroupId", child.Keys);
        Assert.Empty(rootUpdate);
    }

    [Fact]
    public void Balanced_journal_lines_pass_posting_validation()
    {
        var errors = AccountingRules.ValidateJournal(
            new DateOnly(2026, 1, 15),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Opening balance",
            [
                new JournalLineRequest(Guid.CreateVersion7(), null, 125m, 0m),
                new JournalLineRequest(Guid.CreateVersion7(), null, 0m, 125m),
            ],
            requireBalanced: true);

        Assert.Empty(errors);
    }

    [Fact]
    public void Unbalanced_or_two_sided_journal_lines_are_rejected()
    {
        var unbalanced = AccountingRules.ValidateJournal(
            new DateOnly(2026, 1, 15),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Opening balance",
            [
                new JournalLineRequest(Guid.CreateVersion7(), null, 125m, 0m),
                new JournalLineRequest(Guid.CreateVersion7(), null, 0m, 124m),
            ],
            requireBalanced: true);
        var twoSided = AccountingRules.ValidateJournal(
            new DateOnly(2026, 1, 15),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            "Invalid line",
            [
                new JournalLineRequest(Guid.CreateVersion7(), null, 125m, 1m),
                new JournalLineRequest(Guid.CreateVersion7(), null, 0m, 124m),
            ]);

        Assert.Contains("lines", unbalanced.Keys);
        Assert.Contains("lines", twoSided.Keys);
    }
}
