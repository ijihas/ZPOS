// Supported countries (spec 4.1) with the defaults applied when a company is created, and the phone rules used at sign-up.
namespace PosSaas.Tenancy.Domain;

/// <param name="DialCode">International calling code with "+", e.g. "+91".</param>
/// <param name="PhoneDigits">Allowed length of the national number (without the dial code or a leading 0).</param>
/// <param name="TaxNumberLabel">What the tax registration number is called: GSTIN in India, TRN in the GCC.</param>
public sealed record CountryProfile(
    string Code, string Name, string Currency, string Timezone, TaxMode TaxMode,
    string DialCode, int[] PhoneDigits, string TaxNumberLabel);

public static class Countries
{
    /// <summary>
    /// Kuwait and Qatar have no VAT in force, so they default to TaxMode.None; the company can switch to GCC VAT
    /// in settings (Phase 3) when it applies. See DECISIONS D-012.
    /// </summary>
    public static readonly IReadOnlyList<CountryProfile> All =
    [
        new("IN", "India", "INR", "Asia/Kolkata", TaxMode.IndiaGST, "+91", [10], "GSTIN"),
        new("AE", "United Arab Emirates", "AED", "Asia/Dubai", TaxMode.GCCVAT, "+971", [8, 9], "TRN"),
        new("SA", "Saudi Arabia", "SAR", "Asia/Riyadh", TaxMode.GCCVAT, "+966", [8, 9], "TRN"),
        new("QA", "Qatar", "QAR", "Asia/Qatar", TaxMode.None, "+974", [8], "TRN"),
        new("OM", "Oman", "OMR", "Asia/Muscat", TaxMode.GCCVAT, "+968", [8], "TRN"),
        new("KW", "Kuwait", "KWD", "Asia/Kuwait", TaxMode.None, "+965", [8], "TRN"),
        new("BH", "Bahrain", "BHD", "Asia/Bahrain", TaxMode.GCCVAT, "+973", [8], "TRN"),
    ];

    public static CountryProfile? Find(string? code) =>
        All.FirstOrDefault(c => string.Equals(c.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static CountryProfile? FindByDialCode(string? dialCode)
    {
        var digits = new string((dialCode ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return digits.Length == 0 ? null : All.FirstOrDefault(c => c.DialCode == "+" + digits);
    }
}

public static class PhoneNumbers
{
    /// <summary>
    /// The national number as digits only (spaces, dashes, dots and brackets removed, one leading trunk "0" dropped),
    /// or null when it is not a valid length for the country. Indian mobile numbers must start with 6–9.
    /// </summary>
    public static string? Normalize(CountryProfile country, string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();
        if (trimmed.Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '-' or '.' or '(' or ')'))) return null;

        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith('0')) digits = digits[1..];
        if (!country.PhoneDigits.Contains(digits.Length)) return null;
        if (country.Code == "IN" && digits[0] is < '6' or > '9') return null;
        return digits;
    }
}
