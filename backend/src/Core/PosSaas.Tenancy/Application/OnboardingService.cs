// Spec 4.1 step 5: creates a company with its head office, system roles, Owner membership, the always-on apps
// (Inventory & Accounts), a 14-day trial, default settings (tax, receipt, financial year) and payment methods.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tax;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed class OnboardingService(
    AppDbContext db,
    ICompanyMembershipDirectory memberships,
    ICompanyModuleActivator modules,
    ICompanySubscriptions subscriptions,
    IAuditLog audit,
    CompanyQueries queries)
{
    public const string HeadOfficeName = "Head office";

    /// <summary>Creates the company and saves it; does not change the caller's session (see <see cref="ICompanySessionIssuer"/>).</summary>
    public async Task<Result<MyCompanyResponse>> CreateCompanyAsync(CreateCompanyRequest request, Guid userId, CancellationToken ct)
    {
        var country = Countries.Find(request.Country);
        if (Validate(request, country) is { } invalid) return invalid;

        var name = request.Name.Trim();
        var prefix = CompanyCodes.PrefixFor(name);
        var taken = await db.Set<Company>().Where(c => c.Code.StartsWith(prefix + "-")).Select(c => c.Code).ToListAsync(ct);

        var company = new Company
        {
            Name = name,
            Code = CompanyCodes.Next(prefix, taken),
            Industry = Blank(request.Industry),
            Country = country!.Code,
            Currency = (Blank(request.Currency) ?? country.Currency).ToUpperInvariant(),
            Timezone = Blank(request.Timezone) ?? country.Timezone,
            TaxMode = country.TaxMode,
            TaxRegistrationNo = Blank(request.TaxRegistrationNo)?.ToUpperInvariant(),
            Address = Blank(request.Address),
            DefaultLanguage = request.DefaultLanguage ?? Languages.English,
            CreatedByUserId = userId,
        };

        // India: the GSTIN's first two digits are the company's state (place of supply for GST).
        company.StateCode = company.Country == "IN" ? TaxNumbers.StateOfGstin(company.TaxRegistrationNo) : null;

        db.Add(company);
        db.Add(new Branch { TenantId = company.Id, Name = HeadOfficeName, Code = "BR1", IsHeadOffice = true });
        db.Add(CompanyDefaults.Settings(company));
        db.AddRange(CompanyDefaults.PaymentMethods(company));
        memberships.StageCompanyAccess(company.Id, userId);
        modules.StageDefaultApps(company.Id);
        subscriptions.StageTrial(company.Id);
        audit.Record(AuditActions.CompanyCreated, nameof(Company), company.Id, new { company.Name, company.Code, company.Country }, company.Id);
        await db.SaveChangesAsync(ct);

        return (await queries.GetMineAsync(userId, ct)).Single(c => c.Id == company.Id);
    }

    private static Error? Validate(CreateCompanyRequest request, CountryProfile? country)
    {
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(request.Name), "name", "validation.required")
            .AddIf(request.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(country is null, "country", "validation.unsupported_country")
            .AddIf(Blank(request.Currency) is { } c && !IsCurrencyCode(c), "currency", "validation.invalid_value")
            .AddIf(Blank(request.Timezone) is { } tz && !TimeZoneInfo.TryFindSystemTimeZoneById(tz, out _), "timezone", "validation.invalid_value")
            .AddIf(Blank(request.Industry) is { } industry && !Industries.IsKnown(industry), "industry", "validation.invalid_value")
            .AddIf(request.TaxRegistrationNo?.Trim().Length > 32, "taxRegistrationNo", "validation.too_long")
            .AddIf(request.Address?.Trim().Length > 500, "address", "validation.too_long")
            .AddIf(request.DefaultLanguage is { } l && !Languages.Supported.Contains(l), "defaultLanguage", "validation.invalid_value");
        return errors.ToError();
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsCurrencyCode(string value) => value.Length == 3 && value.All(char.IsAsciiLetter);
}
