using PosSaas.Taxes.Application;
using PosSaas.Taxes.Domain;

namespace PosSaas.UnitTests;

public sealed class TaxMasterRulesTests
{
    [Fact]
    public void Validate_NoTaxRejectsNonZeroComponentRates()
    {
        var errors = TaxMasterRules.Validate(new CreateTaxMasterRequest(
            "NONE",
            "No Tax",
            "GB",
            TaxType.NoTax,
            0m,
            new DateOnly(2026, 1, 1),
            null,
            false,
            true,
            [Guid.NewGuid()],
            [new TaxCalculationRowRequest(1, "No Tax", TaxCalculationType.Other, null, 2m, TaxCalculationBase.NetAmount)]));

        Assert.Contains("calculationRows", errors.Keys);
    }

    [Fact]
    public void Validate_RejectsRateVersionWithEndBeforeStart()
    {
        var errors = TaxMasterRules.Validate(new CreateTaxMasterRequest(
            "VAT",
            "VAT",
            "GB",
            TaxType.Vat,
            20m,
            new DateOnly(2026, 1, 2),
            new DateOnly(2026, 1, 1),
            false,
            true,
            [Guid.NewGuid()],
            [new TaxCalculationRowRequest(1, "VAT", TaxCalculationType.Other, null, 20m, TaxCalculationBase.NetAmount)]));

        Assert.Contains("effectiveTo", errors.Keys);
    }
}
