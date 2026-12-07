// Company endpoints under /api/companies: list my companies, create a company (placeholder logic).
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

    private static async Task<Results<Created<MyCompanyResponse>, ValidationProblem, Conflict<ProblemHttpResult>>> CreateCompany(
        CreateCompanyRequest request,
        ITenantContext context,
        AppDbContext db,
        ICompanyMembershipDirectory memberships,
        CancellationToken ct)
    {
        var language = request.DefaultLanguage ?? Languages.English;
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name)) errors["name"] = ["Name is required."];
        if (string.IsNullOrWhiteSpace(request.Code)) errors["code"] = ["Code is required."];
        if (!Languages.Supported.Contains(language)) errors["defaultLanguage"] = ["Must be 'en' or 'ar'."];
        if (errors.Count > 0) return TypedResults.ValidationProblem(errors);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Set<Company>().AnyAsync(c => c.Code == code, ct))
        {
            return TypedResults.Conflict(TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict, title: $"Company code '{code}' is already taken."));
        }

        var company = new Company
        {
            Name = request.Name.Trim(),
            Code = code,
            BusinessType = request.BusinessType,
            DefaultLanguage = language,
            LogoUrl = request.LogoUrl,
        };
        db.Add(company);
        db.Add(new Branch { TenantId = company.Id, Name = "Head office", IsHeadOffice = true });
        memberships.AddOwner(company.Id, context.UserId!.Value);
        await db.SaveChangesAsync(ct);

        var response = new MyCompanyResponse(
            company.Id, company.Name, company.Code, company.BusinessType, company.Plan, company.Status,
            company.LogoUrl, company.DefaultLanguage, "Owner", ActiveAppCount: 0, ActiveUserCount: 1);
        return TypedResults.Created($"/api/companies/{company.Id}", response);
    }
}
