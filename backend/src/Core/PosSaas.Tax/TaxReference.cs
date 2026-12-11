// Tax reference data (spec 5.2): the GST slabs, Indian states with their GST state codes, GCC VAT rates, and the
// format checks for GSTIN and TRN.
using System.Text.RegularExpressions;

namespace PosSaas.Tax;

public static class GstRates
{
    /// <summary>The GST slabs offered for items and services.</summary>
    public static readonly decimal[] Standard = [0m, 5m, 12m, 18m, 28m];

    public static bool IsStandard(decimal rate) => Standard.Contains(rate);
}

public static class VatRates
{
    /// <summary>Standard VAT rate per GCC country; Qatar and Kuwait have no VAT yet (DECISIONS D-026).</summary>
    public static readonly IReadOnlyDictionary<string, decimal> ByCountry = new Dictionary<string, decimal>
    {
        ["AE"] = 5m,
        ["SA"] = 15m,
        ["OM"] = 5m,
        ["BH"] = 10m,
        ["QA"] = 0m,
        ["KW"] = 0m,
    };

    public static decimal For(string country) => ByCountry.GetValueOrDefault(country.ToUpperInvariant());
}

public sealed record IndiaState(string Code, string Name);

/// <summary>States and union territories with their two-digit GST state code (the first two digits of a GSTIN).</summary>
public static class IndiaStates
{
    public static readonly IReadOnlyList<IndiaState> All =
    [
        new("01", "Jammu and Kashmir"), new("02", "Himachal Pradesh"), new("03", "Punjab"), new("04", "Chandigarh"),
        new("05", "Uttarakhand"), new("06", "Haryana"), new("07", "Delhi"), new("08", "Rajasthan"), new("09", "Uttar Pradesh"),
        new("10", "Bihar"), new("11", "Sikkim"), new("12", "Arunachal Pradesh"), new("13", "Nagaland"), new("14", "Manipur"),
        new("15", "Mizoram"), new("16", "Tripura"), new("17", "Meghalaya"), new("18", "Assam"), new("19", "West Bengal"),
        new("20", "Jharkhand"), new("21", "Odisha"), new("22", "Chhattisgarh"), new("23", "Madhya Pradesh"), new("24", "Gujarat"),
        new("26", "Dadra and Nagar Haveli and Daman and Diu"), new("27", "Maharashtra"), new("29", "Karnataka"), new("30", "Goa"),
        new("31", "Lakshadweep"), new("32", "Kerala"), new("33", "Tamil Nadu"), new("34", "Puducherry"),
        new("35", "Andaman and Nicobar Islands"), new("36", "Telangana"), new("37", "Andhra Pradesh"), new("38", "Ladakh"),
    ];

    public static IndiaState? Find(string? code) => code is null ? null : All.FirstOrDefault(s => s.Code == code.Trim());

    public static bool IsKnown(string? code) => Find(code) is not null;
}

public static partial class TaxNumbers
{
    /// <summary>15 characters: state code, PAN (5 letters, 4 digits, 1 letter), entity number, "Z", check character.</summary>
    public static bool IsValidGstin(string? value) => value is not null && Gstin().IsMatch(value.Trim().ToUpperInvariant())
        && IndiaStates.IsKnown(value.Trim()[..2]);

    /// <summary>GCC VAT registration numbers (TRN / VATIN) are 15 digits.</summary>
    public static bool IsValidTrn(string? value) => value is not null && Trn().IsMatch(value.Trim());

    /// <summary>The GST state code a GSTIN belongs to (its first two digits), or null when it is not a valid GSTIN.</summary>
    public static string? StateOfGstin(string? gstin) => IsValidGstin(gstin) ? gstin!.Trim()[..2] : null;

    /// <summary>Validates <paramref name="value"/> as the tax number used under <paramref name="regime"/>; any value passes when there is no tax.</summary>
    public static bool IsValidFor(TaxRegime regime, string? value) => regime switch
    {
        TaxRegime.IndiaGst => IsValidGstin(value),
        TaxRegime.GccVat => IsValidTrn(value),
        _ => true,
    };

    /// <summary>
    /// India GST place of supply: inter-state when the customer's state is known and differs from the company's.
    /// Walk-in customers (no state) are intra-state.
    /// </summary>
    public static bool IsInterState(string? companyState, string? customerState) =>
        !string.IsNullOrWhiteSpace(companyState) && !string.IsNullOrWhiteSpace(customerState) && companyState.Trim() != customerState.Trim();

    [GeneratedRegex(@"^\d{2}[A-Z]{5}\d{4}[A-Z][1-9A-Z]Z[0-9A-Z]$")]
    private static partial Regex Gstin();

    [GeneratedRegex(@"^\d{15}$")]
    private static partial Regex Trn();
}
