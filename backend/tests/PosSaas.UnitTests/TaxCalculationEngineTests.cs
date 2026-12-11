using PosSaas.Taxes.Application;
using PosSaas.Taxes.Domain;

namespace PosSaas.UnitTests;

public sealed class TaxCalculationEngineTests
{
    private readonly TaxCalculationEngine _engine = new();

    [Fact]
    public void Calculate_ExclusiveRows_UsesRequestedBaseAndPriorTax()
    {
        var result = _engine.Calculate(new TaxCalculationInput(
            IsInclusive: false,
            NetAmount: 100m,
            GrossAmount: 110m,
            ItemQuantity: 2m,
            FixedAmount: 25m,
            EligibleProfitMargin: 0m,
            CurrencyScale: 2,
            Rows:
            [
                new(1, "VAT", TaxCalculationType.OutputTax, 10m, TaxCalculationBase.NetAmount),
                new(2, "Surcharge", TaxCalculationType.Adjustment, 5m, TaxCalculationBase.PreviousTax),
            ]));

        Assert.Equal(10m, result[0].TaxAmount);
        Assert.Equal(10m, result[1].CalculationBase);
        Assert.Equal(0.5m, result[1].TaxAmount);
    }

    [Fact]
    public void Calculate_InclusiveComponents_SharesInclusiveGrossAcrossRows()
    {
        var result = _engine.Calculate(new TaxCalculationInput(
            IsInclusive: true,
            NetAmount: 100m,
            GrossAmount: 115m,
            ItemQuantity: 1m,
            FixedAmount: 0m,
            EligibleProfitMargin: 0m,
            CurrencyScale: 2,
            Rows:
            [
                new(1, "A", TaxCalculationType.OutputTax, 5m, TaxCalculationBase.GrossAmount),
                new(2, "B", TaxCalculationType.OutputTax, 10m, TaxCalculationBase.GrossAmount),
            ]));

        Assert.Equal(5m, result[0].TaxAmount);
        Assert.Equal(10m, result[1].TaxAmount);
    }

    [Fact]
    public void Calculate_InclusiveNetAmount_RemainsAnExclusiveTaxableBase()
    {
        var result = _engine.Calculate(new TaxCalculationInput(
            IsInclusive: true,
            NetAmount: 100m,
            GrossAmount: 120m,
            ItemQuantity: 1m,
            FixedAmount: 0m,
            EligibleProfitMargin: 0m,
            CurrencyScale: 2,
            Rows: [new(1, "VAT", TaxCalculationType.OutputTax, 20m, TaxCalculationBase.NetAmount)]));

        Assert.Equal(20m, result[0].TaxAmount);
    }

    [Fact]
    public void Calculate_ProfitTax_UsesOnlyExplicitlyEligibleMargin()
    {
        var result = _engine.Calculate(new TaxCalculationInput(
            IsInclusive: false,
            NetAmount: 500m,
            GrossAmount: 550m,
            ItemQuantity: 1m,
            FixedAmount: 0m,
            EligibleProfitMargin: 80m,
            CurrencyScale: 2,
            Rows: [new(1, "Margin Tax", TaxCalculationType.ProfitTax, 20m, TaxCalculationBase.NetAmount)]));

        Assert.Equal(80m, result[0].CalculationBase);
        Assert.Equal(16m, result[0].TaxAmount);
    }

    [Fact]
    public void Calculate_RejectsCurrencyScaleOutsideSupportedRange()
    {
        var input = new TaxCalculationInput(false, 0m, 0m, 0m, 0m, 0m, 7, []);
        Assert.Throws<ArgumentOutOfRangeException>(() => _engine.Calculate(input));
    }
}
