// Request/response shapes for the companies endpoints.
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record MyCompanyResponse(
    Guid Id,
    string Name,
    string Code,
    BusinessType BusinessType,
    SubscriptionPlan Plan,
    CompanyStatus Status,
    string? LogoUrl,
    string DefaultLanguage,
    string Role,
    int ActiveAppCount,
    int ActiveUserCount);

public sealed record CreateCompanyRequest(
    string Name,
    string? Code,
    BusinessType BusinessType,
    string? DefaultLanguage,
    string? LogoUrl,
    DateOnly? FinancialYearStartDate = null,
    DateOnly? FinancialYearEndDate = null,
    string? ContactPerson = null,
    string? MobileNumber = null,
    string? WhatsAppNumber = null,
    string? EmailAddress = null,
    string? Website = null,
    string? CountryCode = null,
    string? StateRegion = null,
    string? City = null,
    string? AddressLine1 = null,
    string? AddressLine2 = null,
    string? PostalCode = null,
    string? BaseCurrency = null,
    string? BranchName = null,
    string? BranchCode = null,
    string? TaxType = null,
    string? TaxRegistrationNumber = null,
    decimal? DefaultTaxRate = null,
    bool TaxInclusivePricing = false,
    bool TaxExclusivePricing = true);
