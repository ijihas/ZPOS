// Applies the tax engine with the selected company's rules (spec 5.2): its tax mode, inclusive/exclusive prices,
// default rate and, in India, the place of supply from the company's and the customer's state (or GSTIN).
// Modules call CalculateAsync when they price a bill; the settings pages use it for the receipt preview.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Tax;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record TaxLineRequest(decimal Quantity, decimal UnitPrice, decimal? TaxRate = null, Discount? Discount = null, string? HsnSac = null, string? Key = null);

public sealed record TaxCalculationRequest(
    IReadOnlyList<TaxLineRequest> Lines,
    Discount? BillDiscount = null,
    // India: the customer's GST state code, or their GSTIN (its first two digits are the state). Neither = walk-in.
    string? CustomerStateCode = null,
    string? CustomerTaxNumber = null);

public sealed record TaxCalculationResponse(TaxMode TaxMode, bool PricesIncludeTax, bool InterState, string Currency, TaxResult Result);

public sealed class TaxService(AppDbContext db, ITenantContext context)
{
    public async Task<TaxContext> ContextAsync(string? customerStateCode, string? customerTaxNumber, CancellationToken ct)
    {
        var (company, settings) = await LoadAsync(ct);
        return ContextFor(company, settings, customerStateCode, customerTaxNumber);
    }

    /// <summary>
    /// The rules for a document with another party (a supplier's or customer's state / GSTIN), with the document's own
    /// inclusive/exclusive choice, and the company's default rate for lines without one.
    /// </summary>
    public async Task<(TaxContext Context, decimal DefaultRate)> DocumentContextAsync(
        string? partyStateCode, string? partyTaxNumber, bool pricesIncludeTax, CancellationToken ct)
    {
        var (company, settings) = await LoadAsync(ct);
        var context = ContextFor(company, settings, partyStateCode, partyTaxNumber) with { PricesIncludeTax = pricesIncludeTax };
        return (context, settings.DefaultTaxRate);
    }

    public async Task<Result<TaxCalculationResponse>> CalculateAsync(TaxCalculationRequest request, CancellationToken ct)
    {
        var (company, settings) = await LoadAsync(ct);
        var taxContext = ContextFor(company, settings, request.CustomerStateCode, request.CustomerTaxNumber);
        var lines = (request.Lines ?? []).Select(l => new TaxLineInput(l.Quantity, l.UnitPrice, l.TaxRate ?? settings.DefaultTaxRate, l.Discount, l.HsnSac, l.Key)).ToList();

        var result = TaxCalculator.Calculate(lines, request.BillDiscount, taxContext);
        if (result.IsFailure) return result.Error;
        return new TaxCalculationResponse(company.TaxMode, settings.PricesIncludeTax, taxContext.InterState, company.Currency, result.Value);
    }

    private static TaxContext ContextFor(Company company, CompanySettings settings, string? customerStateCode, string? customerTaxNumber)
    {
        var regime = company.TaxMode.ToRegime();
        var customerState = TaxNumbers.StateOfGstin(customerTaxNumber) ?? (string.IsNullOrWhiteSpace(customerStateCode) ? null : customerStateCode.Trim());
        var interState = regime == TaxRegime.IndiaGst && TaxNumbers.IsInterState(company.StateCode, customerState);
        return new TaxContext(regime, settings.PricesIncludeTax, interState);
    }

    private async Task<(Company, CompanySettings)> LoadAsync(CancellationToken ct)
    {
        var company = await db.Set<Company>().AsNoTracking().FirstAsync(c => c.Id == context.TenantId, ct);
        var settings = await db.Set<CompanySettings>().AsNoTracking().FirstOrDefaultAsync(ct) ?? CompanyDefaults.Settings(company);
        return (company, settings);
    }
}
