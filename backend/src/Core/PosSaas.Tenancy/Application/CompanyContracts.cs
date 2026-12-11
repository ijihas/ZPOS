// Request/response shapes for the companies endpoints.
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record MyCompanyResponse(
    Guid Id,
    string Name,
    string Code,
    string? Industry,
    string Country,
    string Currency,
    string Timezone,
    TaxMode TaxMode,
    string? TaxRegistrationNo,
    string? Address,
    CompanyStatus Status,
    string? LogoUrl,
    string DefaultLanguage,
    string Role,
    int ActiveAppCount,
    int ActiveUserCount,
    SubscriptionSummary? Subscription);

/// <summary>Spec 4.1 step 5. Currency, timezone and tax mode default from the country when omitted.</summary>
public sealed record CreateCompanyRequest(
    string Name,
    string? Country,
    string? Currency = null,
    string? Timezone = null,
    string? Industry = null,
    string? TaxRegistrationNo = null,
    string? Address = null,
    string? DefaultLanguage = null,
    // Onboarding details from the company-creation screen (all optional).
    string? Code = null,
    string? LogoUrl = null,
    DateOnly? FinancialYearStartDate = null,
    DateOnly? FinancialYearEndDate = null,
    string? ContactPerson = null,
    string? MobileNumber = null,
    string? WhatsAppNumber = null,
    string? EmailAddress = null,
    string? Website = null,
    string? StateRegion = null,
    string? City = null,
    string? AddressLine1 = null,
    string? AddressLine2 = null,
    string? PostalCode = null,
    string? BranchName = null,
    string? BranchCode = null,
    string? TaxType = null,
    decimal? DefaultTaxRate = null,
    bool? TaxInclusivePricing = null,
    // The same values under the company-creation screen's names.
    string? CountryCode = null,
    string? BaseCurrency = null,
    string? TaxRegistrationNumber = null,
    string? BusinessType = null,
    bool? TaxExclusivePricing = null)
{
    public string? EffectiveCountry => Blank(Country) ?? Blank(CountryCode);
    public string? EffectiveCurrency => Blank(Currency) ?? Blank(BaseCurrency);
    public string? EffectiveTaxNumber => Blank(TaxRegistrationNo) ?? Blank(TaxRegistrationNumber);
    public string? EffectiveIndustry => Blank(Industry) ?? Blank(BusinessType)?.ToLowerInvariant();

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>The new company, and a session with it selected (head office), so the client can switch to it at once.</summary>
public sealed record CreateCompanyResponse(MyCompanyResponse Company, object Session);

public sealed record CountryResponse(
    string Code, string Name, string Currency, string Timezone, TaxMode TaxMode, string DialCode, int[] PhoneDigits, string TaxNumberLabel);
