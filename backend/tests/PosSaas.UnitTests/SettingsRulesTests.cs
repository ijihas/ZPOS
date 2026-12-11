// Phase 3 rules: financial-year labels and number format, customer phone normalization, logo file checks, defaults.
using PosSaas.Customers.Domain;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.UnitTests;

public class NumberFormatTests
{
    [Theory]
    [InlineData(2026, 4, 1, 4, "2627")] // first day of the Indian financial year
    [InlineData(2027, 3, 31, 4, "2627")] // last day
    [InlineData(2026, 3, 31, 4, "2526")]
    [InlineData(2026, 12, 8, 1, "2026")] // calendar year (GCC)
    [InlineData(2099, 7, 1, 7, "9900")] // wraps the century
    public void Financial_year_label(int y, int m, int d, int startMonth, string expected) =>
        Assert.Equal(expected, NumberFormat.FinancialYear(new DateOnly(y, m, d), startMonth));

    [Fact]
    public void Number_format_with_and_without_optional_parts()
    {
        Assert.Equal("LD-BR1-2627-000123", NumberFormat.Format("LD", "BR1", "2627", 123, 6));
        Assert.Equal("INV-0042", NumberFormat.Format("INV", null, null, 42, 4));
        Assert.Equal("RCP-2026-12345678", NumberFormat.Format("RCP", null, "2026", 12345678, 8));
        Assert.Equal("X-1234567", NumberFormat.Format("X", null, null, 1234567, 4)); // grows past the padding
    }

    [Theory]
    [InlineData("LD", true)]
    [InlineData("INV2026", true)]
    [InlineData("", false)]
    [InlineData("L-D", false)]
    [InlineData("ABCDEFGHIJK", false)]
    public void Prefix_rules(string prefix, bool valid) => Assert.Equal(valid, NumberFormat.IsValidPrefix(prefix));

    [Fact]
    public void Local_date_uses_the_company_time_zone()
    {
        // 31 March 2026, 20:00 UTC is already 1 April in India: a new financial year.
        var utc = new DateTime(2026, 3, 31, 20, 0, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2026, 4, 1), NumberFormat.LocalDate(utc, "Asia/Kolkata"));
        Assert.Equal("2627", NumberFormat.FinancialYear(NumberFormat.LocalDate(utc, "Asia/Kolkata"), 4));
    }
}

public class CustomerPhoneTests
{
    [Theory]
    [InlineData("98450 12345", "9845012345")]
    [InlineData("098450-12345", "9845012345")] // trunk 0 dropped
    [InlineData("+91 98450 12345", "+919845012345")]
    [InlineData("(050) 123.4567", "501234567")]
    [InlineData("12345", null)] // too short
    [InlineData("98450abc45", null)]
    [InlineData("+1234567890123456", null)] // too long
    [InlineData("  ", null)]
    public void Normalize(string raw, string? expected) => Assert.Equal(expected, CustomerPhones.Normalize(raw));

    [Theory]
    [InlineData("98765", "98765")]
    [InlineData("050 12", "5012")]
    [InlineData("ravi", null)]
    [InlineData("12", null)]
    public void Search_digits(string term, string? expected) => Assert.Equal(expected, CustomerPhones.SearchDigits(term));
}

public class LogoAndDefaultsTests
{
    [Fact]
    public void Logo_type_comes_from_the_bytes()
    {
        Assert.Equal("png", LogoFiles.ExtensionOf([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0]));
        Assert.Equal("jpg", LogoFiles.ExtensionOf([0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.Equal("webp", LogoFiles.ExtensionOf("RIFF\0\0\0\0WEBPVP8 "u8));
        Assert.Null(LogoFiles.ExtensionOf("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8));
    }

    [Theory]
    [InlineData("0190f1b2c3d4e5f60718293a4b5c6d7e.png", true)]
    [InlineData("../../etc/passwd.png", false)]
    [InlineData("0190F1B2C3D4E5F60718293A4B5C6D7E.png", false)]
    [InlineData("0190f1b2c3d4e5f60718293a4b5c6d7e.svg", false)]
    public void Logo_names_are_only_generated_ones(string name, bool valid) => Assert.Equal(valid, LogoFiles.IsValidName(name));

    [Fact]
    public void India_defaults_gst_upi_and_april_financial_year()
    {
        var company = new Company { Country = "IN", TaxMode = TaxMode.IndiaGST };
        var settings = CompanyDefaults.Settings(company);
        Assert.Equal((18m, 4, true), (settings.DefaultTaxRate, settings.FinancialYearStartMonth, settings.PricesIncludeTax));
        Assert.Contains(CompanyDefaults.PaymentMethods(company), m => m.Kind == PaymentMethodKind.Upi);
    }

    [Fact]
    public void Gcc_defaults_country_vat_no_upi_and_bilingual_receipts_for_arabic()
    {
        var company = new Company { Country = "SA", TaxMode = TaxMode.GCCVAT, DefaultLanguage = Languages.Arabic };
        var settings = CompanyDefaults.Settings(company);
        Assert.Equal((15m, 1, true), (settings.DefaultTaxRate, settings.FinancialYearStartMonth, settings.ReceiptBilingual));
        Assert.DoesNotContain(CompanyDefaults.PaymentMethods(company), m => m.Kind == PaymentMethodKind.Upi);
        Assert.Equal([0m, 15m], CompanySettingsService.AllowedRates(TaxMode.GCCVAT, "SA"));
        Assert.Equal([0m], CompanySettingsService.AllowedRates(TaxMode.GCCVAT, "KW"));
    }
}
