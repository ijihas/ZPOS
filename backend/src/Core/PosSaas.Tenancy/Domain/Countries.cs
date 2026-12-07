// Supported countries (spec 4.1) with the defaults applied when a company is created.
namespace PosSaas.Tenancy.Domain;

public sealed record CountryProfile(string Code, string Name, string Currency, string Timezone, TaxMode TaxMode);

public static class Countries
{
    /// <summary>
    /// Kuwait and Qatar have no VAT in force, so they default to TaxMode.None; the company can switch to GCC VAT
    /// in settings (Phase 3) when it applies. See DECISIONS D-012.
    /// </summary>
    public static readonly IReadOnlyList<CountryProfile> All =
    [
        new("IN", "India", "INR", "Asia/Kolkata", TaxMode.IndiaGST),
        new("AE", "United Arab Emirates", "AED", "Asia/Dubai", TaxMode.GCCVAT),
        new("SA", "Saudi Arabia", "SAR", "Asia/Riyadh", TaxMode.GCCVAT),
        new("QA", "Qatar", "QAR", "Asia/Qatar", TaxMode.None),
        new("OM", "Oman", "OMR", "Asia/Muscat", TaxMode.GCCVAT),
        new("KW", "Kuwait", "KWD", "Asia/Kuwait", TaxMode.None),
        new("BH", "Bahrain", "BHD", "Asia/Bahrain", TaxMode.GCCVAT),
    ];

    public static CountryProfile? Find(string? code) =>
        All.FirstOrDefault(c => string.Equals(c.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase));
}
