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
    string Country,
    string? Currency = null,
    string? Timezone = null,
    string? Industry = null,
    string? TaxRegistrationNo = null,
    string? Address = null,
    string? DefaultLanguage = null);

/// <summary>The new company, and a session with it selected (head office), so the client can switch to it at once.</summary>
public sealed record CreateCompanyResponse(MyCompanyResponse Company, object Session);

public sealed record CountryResponse(
    string Code, string Name, string Currency, string Timezone, TaxMode TaxMode, string DialCode, int[] PhoneDigits, string TaxNumberLabel);
