// Company endpoints under /api/companies: list a user's companies and atomically create a company.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Endpoints;

internal static class TenancyEndpoints
{
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // A user token is enough: these run before a company is selected.
        var group = endpoints.MapGroup("/api/companies")
            .WithTags("Companies")
            .RequireAuthorization();

        group.MapGet("/mine", GetMyCompanies);
        group.MapPost("/", CreateCompany);

        return endpoints;
    }

    private static async Task<Ok<List<MyCompanyResponse>>> GetMyCompanies(
        ITenantContext context,
        AppDbContext db,
        ICompanyMembershipDirectory memberships,
        ICompanyAppStats appStats,
        CancellationToken ct)
    {
        var mine = await memberships.GetActiveMembershipsAsync(context.UserId!.Value, ct);
        var ids = mine.Select(m => m.CompanyId).ToList();

        var companies = await db.Set<Company>().Where(c => ids.Contains(c.Id)).OrderBy(c => c.Name).ToListAsync(ct);
        var appCounts = await appStats.CountActiveAppsAsync(ids, ct);
        var userCounts = await memberships.CountActiveUsersAsync(ids, ct);
        var roles = mine.ToDictionary(m => m.CompanyId, m => m.RoleName);

        return TypedResults.Ok(companies.Select(c => new MyCompanyResponse(
            c.Id, c.Name, c.Code, c.BusinessType, c.Plan, c.Status, c.LogoUrl, c.DefaultLanguage,
            roles[c.Id], appCounts.GetValueOrDefault(c.Id), userCounts.GetValueOrDefault(c.Id))).ToList());
    }

    private static async Task<IResult> CreateCompany(
        CreateCompanyRequest request,
        ITenantContext context,
        AppDbContext db,
        ICompanyMembershipDirectory memberships,
        CancellationToken ct)
    {
        var language = request.DefaultLanguage ?? Languages.English;
        var errors = CompanyCreationRules.Validate(request);
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var company = new Company();
        var code = string.IsNullOrWhiteSpace(request.Code)
            ? $"CO-{company.Id.ToString("N")[..8].ToUpperInvariant()}"
            : request.Code.Trim().ToUpperInvariant();
        if (await db.Set<Company>().AnyAsync(c => c.Code == code, ct))
        {
            return TypedResults.Conflict(TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict, title: $"Company code '{code}' is already taken."));
        }

        company.Name = request.Name.Trim();
        company.Code = code;
        company.BusinessType = request.BusinessType;
        company.DefaultLanguage = language;
        company.LogoUrl = request.LogoUrl;
        company.ContactPerson = request.ContactPerson?.Trim();
        company.MobileNumber = request.MobileNumber!.Trim();
        company.WhatsAppNumber = request.WhatsAppNumber?.Trim();
        company.EmailAddress = request.EmailAddress!.Trim();
        company.Website = request.Website?.Trim();
        company.CountryCode = request.CountryCode!.Trim().ToUpperInvariant();
        company.StateRegion = request.StateRegion?.Trim();
        company.City = request.City?.Trim();
        company.AddressLine1 = request.AddressLine1?.Trim();
        company.AddressLine2 = request.AddressLine2?.Trim();
        company.PostalCode = request.PostalCode?.Trim();
        company.BaseCurrency = request.BaseCurrency!.Trim().ToUpperInvariant();
        company.TaxType = request.TaxType;
        company.TaxRegistrationNumber = request.TaxType == "NoTax" ? null : request.TaxRegistrationNumber?.Trim();
        company.DefaultTaxRate = request.TaxType == "NoTax" ? null : request.DefaultTaxRate;
        company.TaxInclusivePricing = request.TaxInclusivePricing;

        var branch = new Branch
        {
            TenantId = company.Id,
            Name = request.BranchName!.Trim(),
            Code = request.BranchCode!.Trim().ToUpperInvariant(),
            IsHeadOffice = true,
        };
        var financialYearStart = request.FinancialYearStartDate!.Value;
        var financialYearEnd = request.FinancialYearEndDate!.Value;
        var financialYear = new FinancialYear
        {
            TenantId = company.Id,
            Name = financialYearStart.Year == financialYearEnd.Year
                ? financialYearStart.Year.ToString()
                : $"{financialYearStart.Year}-{financialYearEnd.Year}",
            StartDate = financialYearStart,
            EndDate = financialYearEnd,
            IsDefault = true,
        };

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.Add(company);
            db.Add(branch);
            db.Add(financialYear);
            var initialSeries = VoucherSeriesDefaults.CreateForBranch(branch.Id, financialYear.Id);
            foreach (var series in initialSeries) series.TenantId = company.Id;
            db.AddRange(initialSeries);
            memberships.AddOwner(company.Id, context.UserId!.Value);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var response = new MyCompanyResponse(
                company.Id, company.Name, company.Code, company.BusinessType, company.Plan, company.Status,
                company.LogoUrl, company.DefaultLanguage, "Owner", ActiveAppCount: 0, ActiveUserCount: 1);
            return TypedResults.Created($"/api/companies/{company.Id}", response);
        }
        catch (DbUpdateException)
        {
            return TypedResults.Conflict(TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Company setup conflicts with existing data. Refresh and retry."));
        }
    }
}
