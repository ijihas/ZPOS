// A business using the platform (formerly "tenant"); its Id is the TenantId on every company-owned row.
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class Company : Entity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Unique human-readable code, e.g. "FMT-001".</summary>
    public string Code { get; set; } = string.Empty;

    public BusinessType BusinessType { get; set; }
    public CompanyStatus Status { get; set; } = CompanyStatus.Active;
    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Free;
    public string? LogoUrl { get; set; }

    /// <summary>"en" or "ar".</summary>
    public string DefaultLanguage { get; set; } = Languages.English;

    public string? ContactPerson { get; set; }
    public string? MobileNumber { get; set; }
    public string? WhatsAppNumber { get; set; }
    public string? EmailAddress { get; set; }
    public string? Website { get; set; }
    public string? CountryCode { get; set; }
    public string? StateRegion { get; set; }
    public string? City { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? PostalCode { get; set; }
    public string? BaseCurrency { get; set; }
    public string? TaxType { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public decimal? DefaultTaxRate { get; set; }
    public bool TaxInclusivePricing { get; set; }
}
