// A business using the platform (the tenant); its Id is the TenantId on every company-owned row. Spec 4.2.
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class Company : Entity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Unique human-readable code generated at creation, e.g. "FCL-001".</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>Optional, for reports only (spec 4.1); one of <see cref="Industries.All"/>.</summary>
    public string? Industry { get; set; }

    /// <summary>ISO 3166-1 alpha-2: IN, AE, SA, QA, OM, KW, BH.</summary>
    public string Country { get; set; } = string.Empty;

    /// <summary>ISO 4217, defaulted from the country (editable).</summary>
    public string Currency { get; set; } = string.Empty;

    /// <summary>IANA time zone, e.g. "Asia/Kolkata".</summary>
    public string Timezone { get; set; } = string.Empty;

    /// <summary>GSTIN (India) or TRN (GCC), printed on invoices.</summary>
    public string? TaxRegistrationNo { get; set; }

    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>India only: two-digit GST state code (place of supply for CGST/SGST vs IGST). Spec 5.2.</summary>
    public string? StateCode { get; set; }

    public TaxMode TaxMode { get; set; }
    public string? LogoUrl { get; set; }

    /// <summary>"en" or "ar".</summary>
    public string DefaultLanguage { get; set; } = Languages.English;

    public CompanyStatus Status { get; set; } = CompanyStatus.Active;
    public string? SuspensionReason { get; set; }
    public Guid? CreatedByUserId { get; set; }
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
