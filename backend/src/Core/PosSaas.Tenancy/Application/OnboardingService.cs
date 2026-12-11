// Spec 4.1 step 5: creates a company with its head office, system roles, Owner membership, the always-on apps
// (Inventory & Accounts), a 14-day trial, default settings (tax, receipt, financial year) and payment methods.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Storage;
using PosSaas.Tax;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed class OnboardingService(
    AppDbContext db,
    ICompanyMembershipDirectory memberships,
    ICompanyModuleActivator modules,
    ICompanySubscriptions subscriptions,
    IAuditLog audit,
    CompanyQueries queries,
    IFileStorage files)
{
    public const string HeadOfficeName = "Head office";

    /// <summary>Creates the company and saves it; does not change the caller's session (see <see cref="ICompanySessionIssuer"/>).</summary>
    public async Task<Result<MyCompanyResponse>> CreateCompanyAsync(CreateCompanyRequest request, Guid userId, CancellationToken ct)
    {
        var country = Countries.Find(request.EffectiveCountry);
        if (Validate(request, country) is { } invalid) return invalid;

        var name = request.Name.Trim();
        var prefix = CompanyCodes.PrefixFor(name);
        var taken = await db.Set<Company>().Where(c => c.Code.StartsWith(prefix + "-")).Select(c => c.Code).ToListAsync(ct);

        var company = new Company
        {
            Name = name,
            Code = CompanyCodes.Next(prefix, taken),
            Industry = Industries.IsKnown(request.EffectiveIndustry) ? request.EffectiveIndustry : null,
            Country = country!.Code,
            Currency = (request.EffectiveCurrency ?? country.Currency).ToUpperInvariant(),
            Timezone = Blank(request.Timezone) ?? country.Timezone,
            // "No tax" on the creation screen: the company starts unregistered.
            TaxMode = request.TaxType == "NoTax" ? TaxMode.None : country.TaxMode,
            TaxRegistrationNo = request.TaxType == "NoTax" ? null : request.EffectiveTaxNumber?.ToUpperInvariant(),
            Address = Blank(request.Address) ?? JoinAddress(request),
            ContactPerson = Blank(request.ContactPerson),
            MobileNumber = Blank(request.MobileNumber),
            WhatsAppNumber = Blank(request.WhatsAppNumber),
            EmailAddress = Blank(request.EmailAddress),
            Website = Blank(request.Website),
            CountryCode = country.Code,
            StateRegion = Blank(request.StateRegion),
            City = Blank(request.City),
            AddressLine1 = Blank(request.AddressLine1),
            AddressLine2 = Blank(request.AddressLine2),
            PostalCode = Blank(request.PostalCode),
            BaseCurrency = (request.EffectiveCurrency ?? country.Currency).ToUpperInvariant(),
            TaxType = Blank(request.TaxType),
            TaxRegistrationNumber = request.TaxType == "NoTax" ? null : request.EffectiveTaxNumber?.ToUpperInvariant(),
            DefaultTaxRate = request.TaxType == "NoTax" ? null : request.DefaultTaxRate,
            TaxInclusivePricing = request.TaxInclusivePricing ?? (request.TaxExclusivePricing is { } exclusive ? !exclusive : true),
            DefaultLanguage = request.DefaultLanguage ?? Languages.English,
            CreatedByUserId = userId,
        };

        // India: the GSTIN's first two digits are the company's state (place of supply for GST).
        company.StateCode = company.Country == "IN" ? TaxNumbers.StateOfGstin(company.TaxRegistrationNo) : null;

        if (Blank(request.Code) is { } code)
        {
            code = code.ToUpperInvariant();
            if (await db.Set<Company>().AnyAsync(c => c.Code == code, ct)) return CodeTaken;
            company.Code = code;
        }

        var headOffice = new Branch
        {
            TenantId = company.Id,
            Name = Blank(request.BranchName) ?? HeadOfficeName,
            Code = Blank(request.BranchCode)?.ToUpperInvariant() ?? "BR1",
            IsHeadOffice = true,
        };
        var settings = CompanyDefaults.Settings(company);
        settings.PricesIncludeTax = company.TaxInclusivePricing;
        if (company.DefaultTaxRate is { } rate) settings.DefaultTaxRate = rate;
        if (request.FinancialYearStartDate is { } fyStart) settings.FinancialYearStartMonth = fyStart.Month;
        var financialYear = FinancialYears.Current(company.Id, request.FinancialYearStartDate, request.FinancialYearEndDate, settings.FinancialYearStartMonth);

        db.Add(company);
        db.Add(headOffice);
        db.Add(settings);
        db.Add(financialYear);
        foreach (var series in VoucherSeriesDefaults.CreateForBranch(headOffice.Id, financialYear.Id))
        {
            series.TenantId = company.Id;
            db.Add(series);
        }
        db.AddRange(CompanyDefaults.PaymentMethods(company));
        memberships.StageCompanyAccess(company.Id, userId);
        modules.StageDefaultApps(company.Id);
        subscriptions.StageTrial(company.Id);
        audit.Record(AuditActions.CompanyCreated, nameof(Company), company.Id, new { company.Name, company.Code, company.Country }, company.Id);
        if (CompanyCreationRules.DecodeDataLogo(request.LogoUrl) is { } logo && LogoFiles.ExtensionOf(logo) is { } extension)
        {
            var logoName = $"{Guid.CreateVersion7():N}.{extension}";
            await files.SaveAsync(LogoFiles.StoragePath(company.Id, logoName), new MemoryStream(logo), ct);
            company.LogoUrl = LogoFiles.Url(company.Id, logoName);
        }
        else if (Blank(request.LogoUrl) is { } url && !url.StartsWith("data:", StringComparison.Ordinal)) company.LogoUrl = url;
        await db.SaveChangesAsync(ct);

        return (await queries.GetMineAsync(userId, ct)).Single(c => c.Id == company.Id);
    }

    public static readonly Error CodeTaken = Error.Conflict("company.code_taken", "That company code is already in use.");

    private static string? JoinAddress(CreateCompanyRequest r)
    {
        var parts = new[] { r.AddressLine1, r.AddressLine2, r.City, r.StateRegion, r.PostalCode }.Select(Blank).OfType<string>().ToList();
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    private static Error? Validate(CreateCompanyRequest request, CountryProfile? country)
    {
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(request.Name), "name", "validation.required")
            .AddIf(request.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(country is null, request.Country is null && request.CountryCode is not null ? "countryCode" : "country", "validation.unsupported_country")
            .AddIf(request.EffectiveCurrency is { } c && !IsCurrencyCode(c), request.Currency is null ? "baseCurrency" : "currency", "validation.invalid_value")
            .AddIf(Blank(request.Timezone) is { } tz && !TimeZoneInfo.TryFindSystemTimeZoneById(tz, out _), "timezone", "validation.invalid_value")
            .AddIf(Blank(request.Industry) is { } industry && !Industries.IsKnown(industry), "industry", "validation.invalid_value")
            .AddIf(request.EffectiveTaxNumber?.Length > 32, request.TaxRegistrationNo is null ? "taxRegistrationNumber" : "taxRegistrationNo", "validation.too_long")
            .AddIf(request.Address?.Trim().Length > 500, "address", "validation.too_long")
            .AddIf(request.DefaultLanguage is { } l && !Languages.Supported.Contains(l), "defaultLanguage", "validation.invalid_value");
        foreach (var (field, code) in CompanyCreationRules.Validate(request)) errors.Add(field, code);
        return errors.ToError();
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsCurrencyCode(string value) => value.Length == 3 && value.All(char.IsAsciiLetter);
}
