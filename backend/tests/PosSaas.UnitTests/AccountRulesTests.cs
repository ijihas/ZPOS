// Phase 1 domain rules: company/branch codes, country defaults and phone numbers, password rules, PIN lockout, staff
// rules, permissions.
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Api;
using PosSaas.Identity.Application;
using PosSaas.Identity.Domain;
using PosSaas.SharedKernel.Permissions;
using PosSaas.Tenancy.Domain;

namespace PosSaas.UnitTests;

public class CompanyCodesTests
{
    [Theory]
    [InlineData("Fresh Clean Laundry", "FCL")]
    [InlineData("fresh & clean laundry services ltd", "FCL")]
    [InlineData("Sparkle", "SP")]
    [InlineData("A", "A")]
    [InlineData("مغسلة النور", CompanyCodes.FallbackPrefix)]
    public void Prefix_is_the_initials_of_the_first_three_words(string name, string prefix)
    {
        Assert.Equal(prefix, CompanyCodes.PrefixFor(name));
    }

    [Fact]
    public void Next_code_follows_the_highest_existing_number_for_the_prefix()
    {
        Assert.Equal("FCL-001", CompanyCodes.Next("FCL", []));
        Assert.Equal("FCL-004", CompanyCodes.Next("FCL", ["FCL-001", "FCL-003", "FC-009", "FCLX-007"]));
    }

    [Fact]
    public void Next_branch_code_fills_the_first_gap()
    {
        Assert.Equal("BR1", CompanyCodes.NextBranchCode([]));
        Assert.Equal("BR2", CompanyCodes.NextBranchCode(["BR1", "br3"]));
    }
}

public class CountriesAndPhoneTests
{
    [Theory]
    [InlineData("IN", "INR", "Asia/Kolkata", TaxMode.IndiaGST, "GSTIN")]
    [InlineData("ae", "AED", "Asia/Dubai", TaxMode.GCCVAT, "TRN")]
    [InlineData("SA", "SAR", "Asia/Riyadh", TaxMode.GCCVAT, "TRN")]
    [InlineData("QA", "QAR", "Asia/Qatar", TaxMode.None, "TRN")]
    [InlineData("OM", "OMR", "Asia/Muscat", TaxMode.GCCVAT, "TRN")]
    [InlineData("KW", "KWD", "Asia/Kuwait", TaxMode.None, "TRN")]
    [InlineData("BH", "BHD", "Asia/Bahrain", TaxMode.GCCVAT, "TRN")]
    public void Country_supplies_currency_timezone_tax_defaults_and_tax_number_label(
        string code, string currency, string timezone, TaxMode taxMode, string taxLabel)
    {
        var country = Countries.Find(code);

        Assert.NotNull(country);
        Assert.Equal((currency, timezone, taxMode, taxLabel), (country.Currency, country.Timezone, country.TaxMode, country.TaxNumberLabel));
    }

    [Fact]
    public void Unsupported_country_is_not_found()
    {
        Assert.Null(Countries.Find("US"));
        Assert.Null(Countries.FindByDialCode("+1"));
    }

    [Theory]
    [InlineData("+91", "IN")]
    [InlineData("971", "AE")]
    [InlineData("+973", "BH")]
    public void Country_is_found_by_dial_code(string dialCode, string expected)
    {
        Assert.Equal(expected, Countries.FindByDialCode(dialCode)?.Code);
    }

    [Theory]
    [InlineData("IN", "98450 12345", "9845012345")]
    [InlineData("IN", "098450-12345", "9845012345")]
    [InlineData("AE", "050 123 4567", "501234567")]
    [InlineData("AE", "4 123 4567", "41234567")]
    [InlineData("BH", "3600 1234", "36001234")]
    [InlineData("SA", "(55) 123-4567", "551234567")]
    public void Valid_phone_numbers_are_normalized_to_national_digits(string country, string raw, string expected)
    {
        Assert.Equal(expected, PhoneNumbers.Normalize(Countries.Find(country)!, raw));
    }

    [Theory]
    [InlineData("IN", "12345 67890")] // Indian mobiles start with 6–9
    [InlineData("IN", "98450 1234")] // too short
    [InlineData("AE", "50 123 45678")] // too long
    [InlineData("BH", "3600-12a4")] // letters
    [InlineData("QA", "+974 5555 1234")] // dial code belongs in its own field
    [InlineData("KW", "   ")]
    public void Invalid_phone_numbers_are_rejected(string country, string raw)
    {
        Assert.Null(PhoneNumbers.Normalize(Countries.Find(country)!, raw));
    }

    [Fact]
    public void Industries_are_a_fixed_list()
    {
        Assert.True(Industries.IsKnown("laundry"));
        Assert.False(Industries.IsKnown("Laundry"));
        Assert.False(Industries.IsKnown(null));
    }
}

public class PasswordPolicyTests
{
    [Fact]
    public void Strong_password_passes_every_rule()
    {
        Assert.Empty(PasswordPolicy.Check("Passw0rd!"));
    }

    [Theory]
    [InlineData("Pa0!", "validation.password_too_short")]
    [InlineData("password0!", "validation.password_uppercase")]
    [InlineData("PASSWORD0!", "validation.password_lowercase")]
    [InlineData("Password!!", "validation.password_digit")]
    [InlineData("Password00", "validation.password_special")]
    public void Each_rule_reports_its_own_code(string password, string code)
    {
        Assert.Equal([code], PasswordPolicy.Check(password));
    }

    [Fact]
    public void Empty_password_breaks_every_rule_in_checklist_order()
    {
        Assert.Equal(
            ["validation.password_too_short", "validation.password_uppercase", "validation.password_lowercase", "validation.password_digit",
                "validation.password_special"],
            PasswordPolicy.Check(null));
    }

    [Theory]
    [InlineData("fresh2026", "FRESH2026")]
    [InlineData(" ab12 ", "AB12")]
    public void Referral_codes_are_upper_cased(string raw, string expected)
    {
        Assert.Equal(expected, ReferralCodes.Normalize(raw));
    }

    [Theory]
    [InlineData("AB1")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]
    [InlineData("AB-12")]
    public void Malformed_referral_codes_are_rejected(string raw)
    {
        Assert.Null(ReferralCodes.Normalize(raw));
    }
}


public class PinPolicyTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

    private static UserCompanyMembership WithPin() => new() { PinHash = "hash" };

    [Theory]
    [InlineData("1234", true)]
    [InlineData("0000", true)]
    [InlineData("123", false)]
    [InlineData("12345", false)]
    [InlineData("12a4", false)]
    [InlineData("١٢٣٤", false)]
    [InlineData(null, false)]
    public void Pin_is_exactly_four_ascii_digits(string? pin, bool valid)
    {
        Assert.Equal(valid, PinPolicy.IsValidFormat(pin));
    }

    [Fact]
    public void Fifth_wrong_attempt_locks_for_fifteen_minutes()
    {
        var m = WithPin();

        for (var i = 0; i < 4; i++) Assert.Equal(PinCheck.Wrong, PinPolicy.Register(m, pinMatches: false, Now));
        Assert.Equal(PinCheck.LockedOut, PinPolicy.Register(m, pinMatches: false, Now));

        Assert.Equal(Now.AddMinutes(15), m.PinLockedUntil);
        Assert.Equal(PinCheck.LockedOut, PinPolicy.Register(m, pinMatches: true, Now.AddMinutes(14)));
        Assert.Equal(PinCheck.Success, PinPolicy.Register(m, pinMatches: true, Now.AddMinutes(15).AddSeconds(1)));
    }

    [Fact]
    public void Correct_pin_resets_the_failure_count()
    {
        var m = WithPin();
        for (var i = 0; i < 4; i++) PinPolicy.Register(m, pinMatches: false, Now);

        Assert.Equal(PinCheck.Success, PinPolicy.Register(m, pinMatches: true, Now));
        Assert.Equal(0, m.PinFailedAttempts);
        Assert.Equal(PinCheck.Wrong, PinPolicy.Register(m, pinMatches: false, Now));
    }

    [Fact]
    public void Reset_clears_a_lockout_and_missing_pin_is_reported()
    {
        var m = WithPin();
        for (var i = 0; i < 5; i++) PinPolicy.Register(m, pinMatches: false, Now);

        PinPolicy.Reset(m, "new-hash");

        Assert.False(PinPolicy.IsLocked(m, Now));
        Assert.Equal(PinCheck.NotSet, PinPolicy.Register(new UserCompanyMembership(), pinMatches: true, Now));
    }
}

public class StaffRulesTests
{
    private static readonly Guid BranchA = Guid.NewGuid();
    private static readonly Guid BranchB = Guid.NewGuid();
    private static readonly Actor Owner = new(Guid.NewGuid(), IsOwner: true, AllBranches: true, []);
    private static readonly Actor HeadOfficeManager = new(Guid.NewGuid(), IsOwner: false, AllBranches: true, []);
    private static readonly Actor BranchManager = new(Guid.NewGuid(), IsOwner: false, AllBranches: false, [BranchA]);

    [Fact]
    public void Only_an_owner_can_assign_or_change_the_owner_role()
    {
        Assert.True(StaffRules.CanAssign(Owner, targetIsOwner: false, newRoleIsOwner: true, allBranches: true, []).IsSuccess);
        Assert.Equal(StaffRules.OwnerOnly, StaffRules.CanAssign(HeadOfficeManager, false, newRoleIsOwner: true, true, []).Error);
        Assert.Equal(StaffRules.OwnerOnly, StaffRules.CanAssign(HeadOfficeManager, targetIsOwner: true, false, true, []).Error);
    }

    [Fact]
    public void Branch_manager_can_only_grant_their_own_branches()
    {
        Assert.True(StaffRules.CanAssign(BranchManager, false, false, allBranches: false, [BranchA]).IsSuccess);
        Assert.Equal(StaffRules.BranchScope, StaffRules.CanAssign(BranchManager, false, false, allBranches: false, [BranchB]).Error);
        Assert.Equal(StaffRules.BranchScope, StaffRules.CanAssign(BranchManager, false, false, allBranches: true, []).Error);
        Assert.True(StaffRules.CanAssign(HeadOfficeManager, false, false, allBranches: true, []).IsSuccess);
    }

    [Fact]
    public void Last_owner_cannot_be_removed()
    {
        Assert.Equal(StaffRules.LastOwner, StaffRules.CanRemoveOwner(activeOwnerCount: 1).Error);
        Assert.True(StaffRules.CanRemoveOwner(activeOwnerCount: 2).IsSuccess);
    }

    [Fact]
    public void Nobody_deactivates_themselves_and_only_owners_deactivate_owners()
    {
        Assert.Equal(StaffRules.NotSelf, StaffRules.CanDeactivate(Owner, Owner.UserId, targetIsOwner: true).Error);
        Assert.Equal(StaffRules.OwnerOnly, StaffRules.CanDeactivate(HeadOfficeManager, Guid.NewGuid(), targetIsOwner: true).Error);
        Assert.True(StaffRules.CanDeactivate(HeadOfficeManager, Guid.NewGuid(), targetIsOwner: false).IsSuccess);
    }
}

public class PermissionCatalogTests
{
    private static readonly PermissionCatalog Catalog = Build();

    private static PermissionCatalog Build()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        foreach (var module in ModuleCatalog.All()) module.AddServices(services, configuration);
        var sources = services.Where(d => d.ServiceType == typeof(PermissionSource)).Select(d => (PermissionSource)d.ImplementationInstance!);
        return new PermissionCatalog(sources);
    }

    [Fact]
    public void Owner_holds_the_wildcard()
    {
        Assert.Equal([PermissionClaims.All], Catalog.DefaultsFor(SystemRole.Owner));
        Assert.True(PermissionClaims.Grants([PermissionClaims.All], "anything.at_all"));
    }

    [Fact]
    public void Owner_only_permissions_are_never_a_default_for_other_roles()
    {
        var ownerOnly = Catalog.All.Where(p => p.OwnerOnly).Select(p => p.Key).ToList();
        Assert.Contains("billing.manage", ownerOnly);

        foreach (var role in Enum.GetValues<SystemRole>().Where(r => r != SystemRole.Owner))
        {
            Assert.DoesNotContain(Catalog.DefaultsFor(role), ownerOnly.Contains);
        }
    }

    [Fact]
    public void Staff_cannot_touch_prices_payments_or_settings_by_default()
    {
        var staff = Catalog.DefaultsFor(SystemRole.Staff);

        Assert.Contains("laundry.order.view", staff);
        Assert.Contains("laundry.order.update_status", staff);
        Assert.DoesNotContain("laundry.pricelist.manage", staff);
        Assert.DoesNotContain("laundry.payment.collect", staff);
        Assert.DoesNotContain("branches.manage", staff);
        Assert.DoesNotContain("users.manage", staff);
    }

    [Fact]
    public void Manager_manages_staff_but_not_roles_or_billing()
    {
        var manager = Catalog.DefaultsFor(SystemRole.Manager);

        Assert.Contains("users.manage", manager);
        Assert.DoesNotContain("roles.manage", manager);
        Assert.DoesNotContain("billing.manage", manager);
    }

    [Fact]
    public void Grants_matches_exact_keys_only()
    {
        Assert.True(PermissionClaims.Grants(["orders.void"], "orders.void"));
        Assert.False(PermissionClaims.Grants(["orders.void"], "orders.refund"));
        Assert.False(PermissionClaims.Grants([], "orders.void"));
    }
}
