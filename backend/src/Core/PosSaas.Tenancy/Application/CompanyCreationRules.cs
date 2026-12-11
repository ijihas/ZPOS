using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public static partial class CompanyCreationRules
{
    private static readonly string[] TaxTypes = ["VAT", "GST", "SalesTax", "NoTax"];

    public static Dictionary<string, string[]> Validate(CreateCompanyRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 200)
            errors["name"] = ["Company name is required and must be 200 characters or fewer."];
        if (!string.IsNullOrWhiteSpace(request.Code) && request.Code.Trim().Length > 32)
            errors["code"] = ["Company code must be 32 characters or fewer."];
        ValidateLength(errors, "contactPerson", request.ContactPerson, 200);
        ValidateLength(errors, "mobileNumber", request.MobileNumber, 32);
        ValidateLength(errors, "whatsAppNumber", request.WhatsAppNumber, 32);
        ValidateLength(errors, "emailAddress", request.EmailAddress, 320);
        ValidateLength(errors, "website", request.Website, 2048);
        ValidateLength(errors, "stateRegion", request.StateRegion, 100);
        ValidateLength(errors, "city", request.City, 100);
        ValidateLength(errors, "addressLine1", request.AddressLine1, 200);
        ValidateLength(errors, "addressLine2", request.AddressLine2, 200);
        ValidateLength(errors, "postalCode", request.PostalCode, 32);
        ValidateLength(errors, "taxRegistrationNumber", request.TaxRegistrationNumber, 64);
        if (!Enum.IsDefined(request.BusinessType))
            errors["businessType"] = ["Select a valid business type."];
        if (!Languages.Supported.Contains(request.DefaultLanguage ?? Languages.English))
            errors["defaultLanguage"] = ["Must be 'en' or 'ar'."];
        if (string.IsNullOrWhiteSpace(request.MobileNumber) || request.MobileNumber.Trim().Length > 32)
            errors["mobileNumber"] = ["Mobile number is required and must be 32 characters or fewer."];
        if (string.IsNullOrWhiteSpace(request.EmailAddress)
            || request.EmailAddress.Trim().Length > 320
            || !new EmailAddressAttribute().IsValid(request.EmailAddress.Trim()))
            errors["emailAddress"] = ["Enter a valid email address."];
        if (!string.IsNullOrWhiteSpace(request.Website)
            && (!Uri.TryCreate(request.Website, UriKind.Absolute, out var website)
                || (website.Scheme != Uri.UriSchemeHttp && website.Scheme != Uri.UriSchemeHttps)))
            errors["website"] = ["Website must be a valid HTTP or HTTPS URL."];
        if (request.CountryCode is null || !CountryCodePattern().IsMatch(request.CountryCode.Trim()))
            errors["countryCode"] = ["Enter a two-letter ISO country code."];
        if (request.BaseCurrency is null || !CurrencyCodePattern().IsMatch(request.BaseCurrency.Trim()))
            errors["baseCurrency"] = ["Enter a three-letter ISO 4217 currency code."];
        if (request.FinancialYearStartDate is null)
            errors["financialYearStartDate"] = ["Financial year start date is required."];
        if (request.FinancialYearEndDate is null)
            errors["financialYearEndDate"] = ["Financial year end date is required."];
        if (request.FinancialYearStartDate is { } start
            && request.FinancialYearEndDate is { } end && start > end)
            errors["financialYearEndDate"] = ["Financial year end date must be on or after the start date."];
        if (string.IsNullOrWhiteSpace(request.BranchName) || request.BranchName.Trim().Length > 200)
            errors["branchName"] = ["Head office name is required and must be 200 characters or fewer."];
        if (string.IsNullOrWhiteSpace(request.BranchCode) || request.BranchCode.Trim().Length > 32)
            errors["branchCode"] = ["Branch code is required and must be 32 characters or fewer."];
        if (request.TaxType is null || !TaxTypes.Contains(request.TaxType, StringComparer.Ordinal))
            errors["taxType"] = ["Select VAT, GST, Sales Tax, or No Tax."];
        if (request.TaxType is not "NoTax" && request.DefaultTaxRate is null)
            errors["defaultTaxRate"] = ["A default tax rate is required unless No Tax is selected."];
        if (request.DefaultTaxRate is < 0)
            errors["defaultTaxRate"] = ["Tax rate cannot be negative."];
        if (request.TaxInclusivePricing == request.TaxExclusivePricing)
            errors["taxPricing"] = ["Choose either inclusive or exclusive pricing."];
        if (!IsValidLogo(request.LogoUrl))
            errors["logoUrl"] = ["Logo must be a PNG or JPG image up to 256 KB, or a valid HTTP(S) URL."];
        return errors;
    }

    private static void ValidateLength(Dictionary<string, string[]> errors, string field, string? value, int maxLength)
    {
        if (value?.Length > maxLength)
            errors[field] = [$"{field} must be {maxLength} characters or fewer."];
    }

    private static bool IsValidLogo(string? logo)
    {
        if (string.IsNullOrWhiteSpace(logo)) return true;
        if (Uri.TryCreate(logo, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            return logo.Length <= 2048;

        var prefix = logo.StartsWith("data:image/png;base64,", StringComparison.Ordinal)
            ? "data:image/png;base64,"
            : logo.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal)
                ? "data:image/jpeg;base64,"
                : null;
        if (prefix is null || logo.Length > 350_000) return false;
        try
        {
            return Convert.FromBase64String(logo[prefix.Length..]).Length <= 256 * 1024;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    [GeneratedRegex("^[A-Za-z]{2}$")]
    private static partial Regex CountryCodePattern();

    [GeneratedRegex("^[A-Za-z]{3}$")]
    private static partial Regex CurrencyCodePattern();
}
