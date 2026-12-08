// The tax engine (spec 5.2): one pure method that turns bill lines, discounts and the company's tax rules into
// per-line tax, a per-rate summary and bill totals. The server always recalculates with it (spec 3.7).
//
// Order of work per line: gross = qty × price → line discount → share of the bill discount → tax.
//   • Exclusive prices: taxable = discounted amount; tax added on top.
//   • Inclusive prices: the discounted amount already contains the tax; taxable = amount × 100 / (100 + rate).
//   • India GST: intra-state → CGST + SGST (half the rate each), inter-state → IGST. GCC: VAT. None: no tax.
// Every amount is rounded to 2 places (half away from zero) at line level; totals are sums of the rounded lines.
using PosSaas.SharedKernel;

namespace PosSaas.Tax;

public static class TaxCalculator
{
    public const decimal MaxRate = 100m;

    public static Result<TaxResult> Calculate(IReadOnlyList<TaxLineInput> lines, Discount? billDiscount, TaxContext context)
    {
        if (Validate(lines, billDiscount) is { } invalid) return invalid;

        // 1. Gross and line discount.
        var gross = lines.Select(l => Round(l.Quantity * l.UnitPrice)).ToArray();
        var lineDiscounts = lines.Select((l, i) => DiscountAmount(l.Discount, gross[i])).ToArray();
        if (lineDiscounts.Select((d, i) => d > gross[i]).Any(x => x))
        {
            var errors = new ValidationErrors();
            for (var i = 0; i < lines.Count; i++) errors.AddIf(lineDiscounts[i] > gross[i], $"lines[{i}].discount", "validation.discount_too_large");
            return errors.ToError()!;
        }
        var net = gross.Select((g, i) => g - lineDiscounts[i]).ToArray();

        // 2. Bill discount, shared across the lines in proportion to their net amount.
        var netTotal = net.Sum();
        var billAmount = DiscountAmount(billDiscount, netTotal);
        if (billAmount > netTotal) return new ValidationErrors().Add("billDiscount", "validation.discount_too_large").ToError()!;
        var shares = Allocate(billAmount, net);

        // 3. Tax per line.
        var results = new List<TaxLineResult>(lines.Count);
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var amount = net[i] - shares[i];
            var rate = context.Regime == TaxRegime.None ? 0m : line.TaxRate;
            var (taxable, tax) = Split(amount, rate, context.PricesIncludeTax && context.Regime != TaxRegime.None);
            var (cgst, sgst, igst, vat) = Components(context, rate, taxable, ref tax);

            results.Add(new TaxLineResult(line.Key, line.HsnSac, line.Quantity, line.UnitPrice, gross[i], lineDiscounts[i], shares[i],
                rate, taxable, cgst, sgst, igst, vat, tax, taxable + tax));
        }

        var summary = results
            .GroupBy(r => r.TaxRate)
            .OrderBy(g => g.Key)
            .Select(g => new TaxRateSummary(g.Key, g.Sum(r => r.Taxable), g.Sum(r => r.Cgst), g.Sum(r => r.Sgst), g.Sum(r => r.Igst),
                g.Sum(r => r.Vat), g.Sum(r => r.Tax)))
            .ToList();

        var grand = results.Sum(r => r.Total);
        return new TaxResult(results, summary, gross.Sum(), lineDiscounts.Sum(), billAmount, results.Sum(r => r.Taxable),
            results.Sum(r => r.Tax), 0m, grand);
    }

    /// <summary>Taxable amount and tax for one line's (discounted) amount.</summary>
    private static (decimal Taxable, decimal Tax) Split(decimal amount, decimal rate, bool inclusive)
    {
        if (rate == 0) return (amount, 0m);
        if (inclusive)
        {
            var taxable = Round(amount * 100m / (100m + rate));
            return (taxable, amount - taxable);
        }
        return (amount, Round(amount * rate / 100m));
    }

    /// <summary>
    /// Splits the tax into its parts. Exclusive intra-state GST charges CGST and SGST at half the rate each, so the two
    /// are always equal (the line tax becomes their sum). With inclusive prices the tax is fixed by the price, so CGST
    /// takes the rounded half and SGST the rest.
    /// </summary>
    private static (decimal Cgst, decimal Sgst, decimal Igst, decimal Vat) Components(TaxContext context, decimal rate, decimal taxable, ref decimal tax)
    {
        switch (context.Regime)
        {
            case TaxRegime.IndiaGst when context.InterState:
                return (0m, 0m, tax, 0m);
            case TaxRegime.IndiaGst when !context.PricesIncludeTax:
                var half = Round(taxable * rate / 200m);
                tax = half * 2;
                return (half, half, 0m, 0m);
            case TaxRegime.IndiaGst:
                var cgst = Round(tax / 2m);
                return (cgst, tax - cgst, 0m, 0m);
            case TaxRegime.GccVat:
                return (0m, 0m, 0m, tax);
            default:
                return (0m, 0m, 0m, 0m);
        }
    }

    /// <summary>Shares <paramref name="amount"/> in proportion to <paramref name="weights"/>; the last weighted line takes the rounding rest.</summary>
    private static decimal[] Allocate(decimal amount, decimal[] weights)
    {
        var shares = new decimal[weights.Length];
        var total = weights.Sum();
        if (amount == 0 || total == 0) return shares;

        var last = Array.FindLastIndex(weights, w => w > 0);
        var given = 0m;
        for (var i = 0; i < weights.Length; i++)
        {
            if (i == last) continue;
            shares[i] = Round(amount * weights[i] / total);
            given += shares[i];
        }
        shares[last] = amount - given;
        return shares;
    }

    private static decimal DiscountAmount(Discount? discount, decimal of) => discount switch
    {
        null => 0m,
        { Kind: DiscountKind.Percent } d => Round(of * d.Value / 100m),
        { } d => Round(d.Value),
    };

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static Error? Validate(IReadOnlyList<TaxLineInput> lines, Discount? billDiscount)
    {
        var errors = new ValidationErrors().AddIf(lines.Count == 0, "lines", "validation.required");
        for (var i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            errors
                .AddIf(line.Quantity <= 0, $"lines[{i}].quantity", "validation.must_be_positive")
                .AddIf(line.UnitPrice < 0, $"lines[{i}].unitPrice", "validation.must_not_be_negative")
                .AddIf(line.TaxRate is < 0 or > MaxRate, $"lines[{i}].taxRate", "validation.invalid_value");
            if (InvalidDiscount(line.Discount)) errors.Add($"lines[{i}].discount", "validation.invalid_value");
        }
        if (InvalidDiscount(billDiscount)) errors.Add("billDiscount", "validation.invalid_value");
        return errors.ToError();
    }

    private static bool InvalidDiscount(Discount? discount) =>
        discount is { Value: < 0 } || discount is { Kind: DiscountKind.Percent, Value: > 100 };
}
