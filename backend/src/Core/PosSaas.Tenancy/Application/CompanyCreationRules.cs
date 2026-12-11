// Checks the optional onboarding details of the company-creation screen (contact, address, logo, financial year,
// head office, tax type and pricing). Each is checked only when given; the required fields are checked by
// OnboardingService. Returns field → error code.
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace PosSaas.Tenancy.Application;

public static partial class CompanyCreationRules
{
    public static readonly string[] TaxTypes = ["VAT", "GST", "SalesTax", "NoTax"];

    public static Dictionary<string, string> Validate(CreateCompanyRequest request)
    {
        var errors = new Dictionary<string, string>();
        void TooLong(string field, string? value, int max)
        {
            if (value?.Trim().Length > max) errors[field] = "validation.too_long";
        }

        TooLong("code", request.Code, 32);
        TooLong("contactPerson", request.ContactPerson, 200);
        TooLong("mobileNumber", request.MobileNumber, 32);
        TooLong("whatsAppNumber", request.WhatsAppNumber, 32);
        TooLong("emailAddress", request.EmailAddress, 320);
        TooLong("website", request.Website, 1024);
        TooLong("stateRegion", request.StateRegion, 100);
        TooLong("city", request.City, 100);
        TooLong("addressLine1", request.AddressLine1, 200);
        TooLong("addressLine2", request.AddressLine2, 200);
        TooLong("postalCode", request.PostalCode, 32);
        TooLong("branchName", request.BranchName, 200);
        TooLong("branchCode", request.BranchCode, 16);

        if (!string.IsNullOrWhiteSpace(request.EmailAddress) && !new EmailAddressAttribute().IsValid(request.EmailAddress.Trim()))
            errors["emailAddress"] = "validation.invalid_value";
        if (!string.IsNullOrWhiteSpace(request.Website) && !IsHttpUrl(request.Website.Trim()))
            errors["website"] = "validation.invalid_value";
        if (!string.IsNullOrWhiteSpace(request.CountryCode) && !CountryCodePattern().IsMatch(request.CountryCode.Trim()))
            errors["countryCode"] = "validation.invalid_value";
        if (!string.IsNullOrWhiteSpace(request.BaseCurrency) && !CurrencyCodePattern().IsMatch(request.BaseCurrency.Trim()))
            errors["baseCurrency"] = "validation.invalid_value";
        if (request.FinancialYearStartDate is { } start && request.FinancialYearEndDate is { } end
            && (start > end || end > start.AddYears(1).AddDays(-1)))
            errors["financialYearEndDate"] = "validation.invalid_value";
        if ((request.FinancialYearStartDate is null) != (request.FinancialYearEndDate is null))
            errors["financialYearEndDate"] = "validation.required";
        if (request.TaxType is { } type && !TaxTypes.Contains(type, StringComparer.Ordinal))
            errors["taxType"] = "validation.invalid_value";
        if (request.DefaultTaxRate is < 0 or > 100)
            errors["defaultTaxRate"] = "validation.invalid_value";
        if (request.TaxInclusivePricing is true && request.TaxExclusivePricing is true)
            errors["taxPricing"] = "validation.invalid_value";
        if (!string.IsNullOrWhiteSpace(request.LogoUrl) && !(IsHttpUrl(request.LogoUrl) && request.LogoUrl.Length <= 1024)
            && DecodeDataLogo(request.LogoUrl) is null)
            errors["logoUrl"] = "validation.logo_format";
        return errors;
    }

    /// <summary>The image bytes of a "data:image/png|jpeg;base64,…" logo (at most the logo size limit), else null.</summary>
    public static byte[]? DecodeDataLogo(string? value)
    {
        if (value is null) return null;
        var comma = value.IndexOf(',');
        if (comma < 0 || !(value.StartsWith("data:image/png;base64,", StringComparison.Ordinal)
                           || value.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal))) return null;
        if (value.Length - comma > CompanySettingsService.MaxLogoBytes * 4 / 3 + 4) return null;
        try
        {
            var bytes = Convert.FromBase64String(value[(comma + 1)..]);
            return bytes.Length <= CompanySettingsService.MaxLogoBytes && LogoFiles.ExtensionOf(bytes) is not null ? bytes : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    [GeneratedRegex("^[A-Za-z]{2}$")]
    private static partial Regex CountryCodePattern();

    [GeneratedRegex("^[A-Za-z]{3}$")]
    private static partial Regex CurrencyCodePattern();
}
