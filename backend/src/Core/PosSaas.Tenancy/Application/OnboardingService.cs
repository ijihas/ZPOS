// Spec 4.1: creates a company with its head office, system roles, Owner membership, business-type app and trial.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed class OnboardingService(
    AppDbContext db,
    ICompanyMembershipDirectory memberships,
    ICompanyModuleActivator modules,
    ICompanySubscriptions subscriptions,
    CompanyQueries queries)
{
    public const string HeadOfficeName = "Head office";

    public static readonly Error BusinessTypeComingSoon =
        Error.Conflict("company.business_type_coming_soon", "This business type is coming soon. Only Laundry is available now.");

    public async Task<Result<MyCompanyResponse>> CreateCompanyAsync(CreateCompanyRequest request, Guid userId, CancellationToken ct)
    {
        var country = Countries.Find(request.Country);
        if (Validate(request, country) is { } invalid) return invalid;
        if (!BusinessTypes.IsAvailable(request.BusinessType)) return BusinessTypeComingSoon;

        var name = request.Name.Trim();
        var prefix = CompanyCodes.PrefixFor(name);
        var taken = await db.Set<Company>().Where(c => c.Code.StartsWith(prefix + "-")).Select(c => c.Code).ToListAsync(ct);

        var company = new Company
        {
            Name = name,
            Code = CompanyCodes.Next(prefix, taken),
            BusinessType = request.BusinessType,
            Country = country!.Code,
            Currency = (request.Currency ?? country.Currency).Trim().ToUpperInvariant(),
            Timezone = string.IsNullOrWhiteSpace(request.Timezone) ? country.Timezone : request.Timezone.Trim(),
            TaxMode = country.TaxMode,
            TaxRegistrationNo = string.IsNullOrWhiteSpace(request.TaxRegistrationNo) ? null : request.TaxRegistrationNo.Trim(),
            DefaultLanguage = request.DefaultLanguage ?? Languages.English,
            CreatedByUserId = userId,
        };

        db.Add(company);
        db.Add(new Branch { TenantId = company.Id, Name = HeadOfficeName, Code = "BR1", IsHeadOffice = true });
        memberships.StageCompanyAccess(company.Id, userId);
        modules.StageActivation(company.Id, BusinessTypes.ModuleKeyFor(company.BusinessType)!);
        subscriptions.StageTrial(company.Id);
        await db.SaveChangesAsync(ct);

        return (await queries.GetMineAsync(userId, ct)).Single(c => c.Id == company.Id);
    }

    private static Error? Validate(CreateCompanyRequest request, CountryProfile? country)
    {
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(request.Name), "name", "validation.required")
            .AddIf(request.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(!Enum.IsDefined(request.BusinessType), "businessType", "validation.invalid_value")
            .AddIf(country is null, "country", "validation.unsupported_country")
            .AddIf(request.Currency is { } c && !IsCurrencyCode(c), "currency", "validation.invalid_value")
            .AddIf(!string.IsNullOrWhiteSpace(request.Timezone) && !TimeZoneInfo.TryFindSystemTimeZoneById(request.Timezone.Trim(), out _),
                "timezone", "validation.invalid_value")
            .AddIf(request.TaxRegistrationNo?.Trim().Length > 32, "taxRegistrationNo", "validation.too_long")
            .AddIf(request.DefaultLanguage is { } l && !Languages.Supported.Contains(l), "defaultLanguage", "validation.invalid_value");
        return errors.ToError();
    }

    private static bool IsCurrencyCode(string value) => value.Trim().Length == 3 && value.Trim().All(char.IsAsciiLetter);
}
