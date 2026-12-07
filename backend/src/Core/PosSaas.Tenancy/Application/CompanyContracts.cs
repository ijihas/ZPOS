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
    string Code,
    BusinessType BusinessType,
    string? DefaultLanguage,
    string? LogoUrl);
