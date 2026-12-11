using PosSaas.Taxes.Domain;

namespace PosSaas.Taxes.Application;

public interface ITaxCalculationEngine
{
    IReadOnlyList<TaxCalculationResultRow> Calculate(TaxCalculationInput input);
}

public sealed class TaxCalculationEngine : ITaxCalculationEngine
{
    public IReadOnlyList<TaxCalculationResultRow> Calculate(TaxCalculationInput input)
    {
        if (input.CurrencyScale is < 0 or > 6)
            throw new ArgumentOutOfRangeException(nameof(input), "Currency scale must be between 0 and 6.");
        if (input.NetAmount < 0 || input.GrossAmount < 0 || input.ItemQuantity < 0
            || input.FixedAmount < 0 || input.EligibleProfitMargin < 0)
            throw new ArgumentOutOfRangeException(nameof(input), "Tax calculation amounts cannot be negative.");

        var result = new List<TaxCalculationResultRow>(input.Rows.Count);
        var previousTax = 0m;
        foreach (var row in input.Rows.OrderBy(item => item.RowNumber))
        {
            if (row.Percentage <= -100m || row.Percentage > 100m)
                throw new ArgumentOutOfRangeException(nameof(input), "Component percentages must be greater than -100 and no more than 100.");
            var baseAmount = row.Type == TaxCalculationType.ProfitTax
                ? input.EligibleProfitMargin
                : row.CalculationBase switch
                {
                    TaxCalculationBase.NetAmount => input.NetAmount,
                    TaxCalculationBase.GrossAmount => input.GrossAmount,
                    TaxCalculationBase.PreviousTax => previousTax,
                    TaxCalculationBase.ItemQuantity => input.ItemQuantity,
                    TaxCalculationBase.FixedAmount => input.FixedAmount,
                    _ => throw new ArgumentOutOfRangeException(nameof(row.CalculationBase)),
                };
            var inclusiveRate = row.Type == TaxCalculationType.ProfitTax
                ? input.Rows.Where(item => item.Type == TaxCalculationType.ProfitTax).Sum(item => item.Percentage)
                : row.CalculationBase == TaxCalculationBase.PreviousTax
                    ? 0m
                    : input.Rows.Where(item => item.Type != TaxCalculationType.ProfitTax
                            && item.CalculationBase == row.CalculationBase)
                        .Sum(item => item.Percentage);
            var divisor = input.IsInclusive
                    && (row.Type == TaxCalculationType.ProfitTax || row.CalculationBase == TaxCalculationBase.GrossAmount)
                ? 100m + inclusiveRate
                : 100m;
            if (divisor <= 0m)
                throw new ArgumentOutOfRangeException(nameof(input), "Combined inclusive tax percentage must be greater than -100.");

            var tax = decimal.Round(baseAmount * row.Percentage / divisor, input.CurrencyScale, MidpointRounding.AwayFromZero);
            result.Add(new TaxCalculationResultRow(row.RowNumber, row.ComponentName, row.Type, baseAmount, tax));
            previousTax += tax;
        }

        return result;
    }
}
