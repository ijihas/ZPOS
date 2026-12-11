// Document number rules (spec 5.3), pure so they are unit-tested: financial-year labels and the number format
// "{prefix}-{branch}-{year}-{000123}", e.g. LD-BR1-2627-000123.
namespace PosSaas.Tenancy.Domain;

public static class NumberFormat
{
    public const int DefaultPadding = 6;
    public const int MinPadding = 4;
    public const int MaxPadding = 8;
    public const int MaxPrefixLength = 10;

    /// <summary>
    /// The financial year containing <paramref name="localDate"/>. A year that starts in January is labelled with its
    /// four digits ("2026"); one that starts later spans two calendar years and is labelled "2627" (April 2026–March 2027).
    /// </summary>
    public static string FinancialYear(DateOnly localDate, int startMonth)
    {
        if (startMonth is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(startMonth));
        if (startMonth == 1) return localDate.Year.ToString("0000");
        var startYear = localDate.Month >= startMonth ? localDate.Year : localDate.Year - 1;
        return $"{startYear % 100:00}{(startYear + 1) % 100:00}";
    }

    public static string Format(string prefix, string? branchCode, string? financialYear, long number, int padding)
    {
        var parts = new List<string>(4) { prefix };
        if (!string.IsNullOrEmpty(branchCode)) parts.Add(branchCode);
        if (!string.IsNullOrEmpty(financialYear)) parts.Add(financialYear);
        parts.Add(number.ToString(new string('0', Math.Clamp(padding, MinPadding, MaxPadding))));
        return string.Join('-', parts);
    }

    public static bool IsValidPrefix(string? prefix) =>
        !string.IsNullOrWhiteSpace(prefix) && prefix.Trim().Length <= MaxPrefixLength && prefix.Trim().All(char.IsAsciiLetterOrDigit);

    /// <summary>The financial year start for a country: April in India, January elsewhere.</summary>
    public static int DefaultFinancialYearStart(string country) => country == "IN" ? 4 : 1;

    /// <summary>Converts a UTC instant to the company's local date (falls back to UTC for an unknown zone).</summary>
    public static DateOnly LocalDate(DateTime utc, string timeZone)
    {
        var instant = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone)
            ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant, zone))
            : DateOnly.FromDateTime(instant);
    }
}
