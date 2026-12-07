// Request/response shapes for the companies endpoints.
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record MyCompanyResponse(
    Guid Id,
    string Name,
    string Code,
    BusinessType BusinessType,
    string Country,
    string Currency,
    string Timezone,
    TaxMode TaxMode,
    CompanyStatus Status,
    string? LogoUrl,
    string DefaultLanguage,
    string Role,
    int ActiveAppCount,
    int ActiveUserCount,
    SubscriptionSummary? Subscription);

/// <summary>Spec 4.1 onboarding. Currency, timezone and tax mode default from the country when omitted.</summary>
public sealed record CreateCompanyRequest(
    string Name,
    BusinessType BusinessType,
    string Country,
    string? Currency = null,
    string? Timezone = null,
    string? TaxRegistrationNo = null,
    string? DefaultLanguage = null);

public sealed record CountryResponse(string Code, string Name, string Currency, string Timezone, TaxMode TaxMode);

public sealed record BusinessTypeResponse(BusinessType Type, string? ModuleKey, bool ComingSoon);
