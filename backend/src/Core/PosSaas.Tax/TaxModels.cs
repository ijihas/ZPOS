// Inputs and outputs of the tax engine (spec 5.2). Money is decimal, rounded to 2 places per line.
namespace PosSaas.Tax;

/// <summary>Which tax rules apply: the company's tax mode.</summary>
public enum TaxRegime
{
    None,
    IndiaGst,
    GccVat,
}

public enum DiscountKind
{
    Amount,
    Percent,
}

/// <summary>A line or bill discount: a fixed amount, or a percentage (0–100) of the amount it applies to.</summary>
public sealed record Discount(DiscountKind Kind, decimal Value)
{
    public static Discount Amount(decimal value) => new(DiscountKind.Amount, value);
    public static Discount Percent(decimal value) => new(DiscountKind.Percent, value);
}

/// <summary>
/// One line to tax. <paramref name="UnitPrice"/> is as entered: tax-inclusive or exclusive per
/// <see cref="TaxContext.PricesIncludeTax"/>. <paramref name="TaxRate"/> is a percentage (e.g. 18).
/// </summary>
public sealed record TaxLineInput(decimal Quantity, decimal UnitPrice, decimal TaxRate, Discount? Discount = null, string? HsnSac = null, string? Key = null);

/// <summary>
/// The company's rules for one bill. <paramref name="InterState"/> only matters for India GST: true taxes the bill as IGST,
/// false as CGST + SGST (the default for walk-in customers).
/// </summary>
public sealed record TaxContext(TaxRegime Regime, bool PricesIncludeTax, bool InterState = false);

public sealed record TaxLineResult(
    string? Key,
    string? HsnSac,
    decimal Quantity,
    decimal UnitPrice,
    // Quantity × unit price, as entered.
    decimal Gross,
    decimal LineDiscount,
    // This line's share of the bill discount.
    decimal BillDiscount,
    decimal TaxRate,
    // Amount the tax is charged on, after discounts and without tax.
    decimal Taxable,
    decimal Cgst,
    decimal Sgst,
    decimal Igst,
    decimal Vat,
    decimal Tax,
    // Taxable + tax: what the customer pays for this line.
    decimal Total);

/// <summary>Tax summary per rate, for the receipt and the tax report.</summary>
public sealed record TaxRateSummary(decimal Rate, decimal Taxable, decimal Cgst, decimal Sgst, decimal Igst, decimal Vat, decimal Tax);

public sealed record TaxResult(
    IReadOnlyList<TaxLineResult> Lines,
    IReadOnlyList<TaxRateSummary> Summary,
    // Sum of the lines' gross amounts.
    decimal Subtotal,
    decimal LineDiscountTotal,
    decimal BillDiscountTotal,
    decimal TaxableTotal,
    decimal TaxTotal,
    // Bill-level rounding (0 until cash rounding to 1 / 0.25 is added).
    decimal RoundingAdjustment,
    decimal GrandTotal);
