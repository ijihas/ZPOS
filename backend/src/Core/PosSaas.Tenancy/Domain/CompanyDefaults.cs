// What a new company starts with (spec 5.1, 5.2, 5.5): settings from its country and the standard payment methods.
using PosSaas.Tax;

namespace PosSaas.Tenancy.Domain;

public static class CompanyDefaults
{
    /// <summary>Laundry and most services in India are 18 % GST; GCC companies use their country's VAT rate.</summary>
    public const decimal IndiaDefaultGstRate = 18m;

    public static CompanySettings Settings(Company company) => new()
    {
        TenantId = company.Id,
        PricesIncludeTax = true,
        DefaultTaxRate = company.TaxMode switch
        {
            TaxMode.IndiaGST => IndiaDefaultGstRate,
            TaxMode.GCCVAT => VatRates.For(company.Country),
            _ => 0m,
        },
        ReceiptBilingual = company.DefaultLanguage == Languages.Arabic,
        FinancialYearStartMonth = NumberFormat.DefaultFinancialYearStart(company.Country),
    };

    /// <summary>Cash, card, UPI (India only), bank transfer and credit (on account).</summary>
    public static IEnumerable<PaymentMethod> PaymentMethods(Company company)
    {
        var order = 0;
        PaymentMethod Method(PaymentMethodKind kind, string name, bool reference = false) =>
            new() { TenantId = company.Id, Kind = kind, Name = name, AsksForReference = reference, SortOrder = order++ };

        yield return Method(PaymentMethodKind.Cash, "Cash");
        yield return Method(PaymentMethodKind.Card, "Card", reference: true);
        if (company.Country == "IN") yield return Method(PaymentMethodKind.Upi, "UPI", reference: true);
        yield return Method(PaymentMethodKind.BankTransfer, "Bank transfer", reference: true);
        yield return Method(PaymentMethodKind.Credit, "Credit (on account)");
    }

    public static TaxRegime ToRegime(this TaxMode mode) => mode switch
    {
        TaxMode.IndiaGST => TaxRegime.IndiaGst,
        TaxMode.GCCVAT => TaxRegime.GccVat,
        _ => TaxRegime.None,
    };

    /// <summary>The tax regime the company's country uses when it is registered.</summary>
    public static TaxMode RegisteredTaxMode(string country) => country == "IN" ? TaxMode.IndiaGST : TaxMode.GCCVAT;
}
