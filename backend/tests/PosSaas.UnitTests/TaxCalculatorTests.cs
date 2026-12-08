// Tax engine rules (spec 5.2): India GST intra/inter-state, inclusive/exclusive prices, GCC VAT, discounts, rounding.
using PosSaas.Tax;

namespace PosSaas.UnitTests;

public class TaxCalculatorTests
{
    private static readonly TaxContext IndiaExclusive = new(TaxRegime.IndiaGst, PricesIncludeTax: false);
    private static readonly TaxContext IndiaInclusive = new(TaxRegime.IndiaGst, PricesIncludeTax: true);

    private static TaxResult Calc(TaxContext context, Discount? bill, params TaxLineInput[] lines)
    {
        var result = TaxCalculator.Calculate(lines, bill, context);
        Assert.True(result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        return result.Value;
    }

    [Fact]
    public void India_intra_state_exclusive_splits_cgst_and_sgst_equally()
    {
        var r = Calc(IndiaExclusive, null, new TaxLineInput(2, 50m, 18m, HsnSac: "9971"));

        var line = Assert.Single(r.Lines);
        Assert.Equal(100m, line.Taxable);
        Assert.Equal(9m, line.Cgst);
        Assert.Equal(9m, line.Sgst);
        Assert.Equal(0m, line.Igst);
        Assert.Equal(18m, line.Tax);
        Assert.Equal(118m, r.GrandTotal);
        Assert.Equal("9971", line.HsnSac);
    }

    [Fact]
    public void India_inter_state_charges_igst_only()
    {
        var r = Calc(IndiaExclusive with { InterState = true }, null, new TaxLineInput(1, 100m, 18m));

        var line = Assert.Single(r.Lines);
        Assert.Equal((0m, 0m, 18m), (line.Cgst, line.Sgst, line.Igst));
        Assert.Equal(118m, r.GrandTotal);
    }

    [Fact]
    public void India_inclusive_price_keeps_the_total_and_backs_out_the_tax()
    {
        var r = Calc(IndiaInclusive, null, new TaxLineInput(1, 118m, 18m));

        var line = Assert.Single(r.Lines);
        Assert.Equal(100m, line.Taxable);
        Assert.Equal(18m, line.Tax);
        Assert.Equal(9m, line.Cgst);
        Assert.Equal(9m, line.Sgst);
        Assert.Equal(118m, r.GrandTotal);
    }

    [Fact]
    public void Inclusive_odd_cent_tax_gives_cgst_the_rounded_half_and_sgst_the_rest()
    {
        // 10.00 incl. 5 %: taxable 9.52, tax 0.48 → 0.24 + 0.24; 10.50 incl. 5 %: taxable 10.00, tax 0.50 → 0.25 + 0.25;
        // 1.05 incl. 5 %: taxable 1.00, tax 0.05 → CGST 0.03, SGST 0.02.
        var r = Calc(IndiaInclusive, null, new TaxLineInput(1, 1.05m, 5m));

        var line = Assert.Single(r.Lines);
        Assert.Equal(1.00m, line.Taxable);
        Assert.Equal(0.05m, line.Tax);
        Assert.Equal(0.03m, line.Cgst);
        Assert.Equal(0.02m, line.Sgst);
        Assert.Equal(1.05m, line.Total);
    }

    [Fact]
    public void Exclusive_halves_are_rounded_each_so_cgst_always_equals_sgst()
    {
        // 9.99 at 5 %: half rate 2.5 % → 0.24975 → 0.25 each, tax 0.50 (not round(0.4995) = 0.50 split unevenly).
        var r = Calc(IndiaExclusive, null, new TaxLineInput(1, 9.99m, 5m));

        var line = Assert.Single(r.Lines);
        Assert.Equal(line.Cgst, line.Sgst);
        Assert.Equal(0.25m, line.Cgst);
        Assert.Equal(0.50m, line.Tax);
        Assert.Equal(10.49m, line.Total);
    }

    [Theory]
    [InlineData(5, 100, 5, 105)] // UAE
    [InlineData(15, 100, 15, 115)] // Saudi Arabia
    public void Gcc_vat_exclusive(decimal rate, decimal price, decimal vat, decimal total)
    {
        var r = Calc(new TaxContext(TaxRegime.GccVat, false), null, new TaxLineInput(1, price, rate));

        var line = Assert.Single(r.Lines);
        Assert.Equal(vat, line.Vat);
        Assert.Equal(vat, line.Tax);
        Assert.Equal((0m, 0m, 0m), (line.Cgst, line.Sgst, line.Igst));
        Assert.Equal(total, r.GrandTotal);
    }

    [Fact]
    public void Gcc_vat_inclusive()
    {
        var r = Calc(new TaxContext(TaxRegime.GccVat, true), null, new TaxLineInput(3, 35m, 5m));

        Assert.Equal(100m, r.TaxableTotal);
        Assert.Equal(5m, r.TaxTotal);
        Assert.Equal(105m, r.GrandTotal);
    }

    [Fact]
    public void No_tax_regime_ignores_the_rate()
    {
        var r = Calc(new TaxContext(TaxRegime.None, true), null, new TaxLineInput(1, 50m, 18m));

        Assert.Equal(0m, r.TaxTotal);
        Assert.Equal(0m, r.Lines[0].TaxRate);
        Assert.Equal(50m, r.GrandTotal);
    }

    [Fact]
    public void Line_discount_applies_before_tax()
    {
        var r = Calc(IndiaExclusive, null,
            new TaxLineInput(1, 200m, 18m, Discount.Percent(10)),
            new TaxLineInput(1, 100m, 5m, Discount.Amount(20)));

        Assert.Equal(300m, r.Subtotal);
        Assert.Equal(40m, r.LineDiscountTotal);
        Assert.Equal(180m, r.Lines[0].Taxable);
        Assert.Equal(32.40m, r.Lines[0].Tax);
        Assert.Equal(80m, r.Lines[1].Taxable);
        Assert.Equal(4m, r.Lines[1].Tax);
        Assert.Equal(296.40m, r.GrandTotal);
    }

    [Fact]
    public void Bill_discount_is_shared_in_proportion_and_adds_up_exactly()
    {
        // 10 off three equal lines: 3.33 + 3.33 + 3.34.
        var r = Calc(new TaxContext(TaxRegime.GccVat, false), Discount.Amount(10),
            new TaxLineInput(1, 30m, 5m), new TaxLineInput(1, 30m, 5m), new TaxLineInput(1, 30m, 5m));

        Assert.Equal([3.33m, 3.33m, 3.34m], r.Lines.Select(l => l.BillDiscount));
        Assert.Equal(10m, r.BillDiscountTotal);
        Assert.Equal(80m, r.TaxableTotal);
        Assert.Equal(r.Lines.Sum(l => l.Total), r.GrandTotal);
    }

    [Fact]
    public void Bill_discount_percent_with_inclusive_prices()
    {
        var r = Calc(IndiaInclusive, Discount.Percent(10), new TaxLineInput(1, 118m, 18m), new TaxLineInput(1, 105m, 5m));

        Assert.Equal(22.30m, r.BillDiscountTotal);
        Assert.Equal(200.70m, r.GrandTotal);
        Assert.Equal(r.TaxableTotal + r.TaxTotal, r.GrandTotal);
    }

    [Fact]
    public void Summary_groups_by_rate_for_the_receipt()
    {
        var r = Calc(IndiaExclusive, null,
            new TaxLineInput(1, 100m, 18m), new TaxLineInput(1, 50m, 5m), new TaxLineInput(1, 100m, 18m), new TaxLineInput(1, 10m, 0m));

        Assert.Equal([0m, 5m, 18m], r.Summary.Select(s => s.Rate));
        var gst18 = r.Summary.Single(s => s.Rate == 18m);
        Assert.Equal(200m, gst18.Taxable);
        Assert.Equal(18m, gst18.Cgst);
        Assert.Equal(18m, gst18.Sgst);
        Assert.Equal(r.TaxTotal, r.Summary.Sum(s => s.Tax));
    }

    [Fact]
    public void Fractional_quantities_are_rounded_per_line()
    {
        var r = Calc(new TaxContext(TaxRegime.GccVat, false), null, new TaxLineInput(1.375m, 12.99m, 5m));

        Assert.Equal(17.86m, r.Lines[0].Gross); // 17.86125
        Assert.Equal(0.89m, r.Lines[0].Vat); // 0.893
        Assert.Equal(18.75m, r.GrandTotal);
    }

    [Theory]
    [InlineData(0, 10, 18, null, "lines[0].quantity")]
    [InlineData(1, -1, 18, null, "lines[0].unitPrice")]
    [InlineData(1, 10, 120, null, "lines[0].taxRate")]
    [InlineData(1, 10, 18, 150.0, "lines[0].discount")]
    public void Invalid_lines_are_rejected_on_their_field(decimal qty, decimal price, decimal rate, double? percentOff, string field)
    {
        var discount = percentOff is { } p ? Discount.Percent((decimal)p) : null;
        var result = TaxCalculator.Calculate([new TaxLineInput(qty, price, rate, discount)], null, IndiaExclusive);

        Assert.True(result.IsFailure);
        Assert.Contains(field, result.Error.Fields!.Keys);
    }

    [Fact]
    public void Discounts_larger_than_the_amount_are_rejected()
    {
        Assert.Equal("validation.discount_too_large",
            TaxCalculator.Calculate([new TaxLineInput(1, 10m, 5m, Discount.Amount(11))], null, IndiaExclusive).Error.Fields!["lines[0].discount"][0]);
        Assert.Equal("validation.discount_too_large",
            TaxCalculator.Calculate([new TaxLineInput(1, 10m, 5m)], Discount.Amount(10.01m), IndiaExclusive).Error.Fields!["billDiscount"][0]);
    }

    [Fact]
    public void An_empty_bill_is_rejected()
    {
        Assert.True(TaxCalculator.Calculate([], null, IndiaExclusive).IsFailure);
    }
}

public class TaxReferenceTests
{
    [Theory]
    [InlineData("29ABCDE1234F1Z5", true)]
    [InlineData("29abcde1234f1z5", true)]
    [InlineData("99ABCDE1234F1Z5", false)] // unknown state
    [InlineData("29ABCDE1234F1X5", false)] // 14th char must be Z
    [InlineData("29ABCDE1234F", false)]
    public void Gstin_format(string value, bool valid) => Assert.Equal(valid, TaxNumbers.IsValidGstin(value));

    [Theory]
    [InlineData("100234567800003", true)]
    [InlineData("10023456780000", false)]
    [InlineData("10023456780000A", false)]
    public void Trn_format(string value, bool valid) => Assert.Equal(valid, TaxNumbers.IsValidTrn(value));

    [Fact]
    public void Gstin_gives_its_state() => Assert.Equal("29", TaxNumbers.StateOfGstin("29ABCDE1234F1Z5"));

    [Theory]
    [InlineData("29", "29", false)]
    [InlineData("29", "27", true)]
    [InlineData("29", null, false)] // walk-in customer: intra-state
    [InlineData(null, "27", false)]
    public void Place_of_supply(string? company, string? customer, bool inter) => Assert.Equal(inter, TaxNumbers.IsInterState(company, customer));

    [Fact]
    public void Vat_rates_per_country()
    {
        Assert.Equal(5m, VatRates.For("AE"));
        Assert.Equal(15m, VatRates.For("sa"));
        Assert.Equal(0m, VatRates.For("KW"));
    }
}
