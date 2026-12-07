// Endpoints: /api/companies (mine, onboarding, reference data), /api/branches, and /api/admin/companies + stats.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Endpoints;

internal static class TenancyEndpoints
{
    public static IEndpointRouteBuilder MapTenancyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // A user token is enough: these run before a company is selected.
        var companies = endpoints.MapGroup("/api/companies").WithTags("Companies").RequireAuthorization();

        companies.MapGet("/mine", async (ITenantContext context, CompanyQueries queries, CancellationToken ct) =>
            TypedResults.Ok(await queries.GetMineAsync(context.UserId!.Value, ct)));

        companies.MapPost("/", async (CreateCompanyRequest request, ITenantContext context, OnboardingService onboarding, CancellationToken ct) =>
            (await onboarding.CreateCompanyAsync(request, context.UserId!.Value, ct)).ToCreated(c => $"/api/companies/{c.Id}"));

        // Reference data for the onboarding form.
        companies.MapGet("/countries", () => TypedResults.Ok(Countries.All.Select(c =>
            new CountryResponse(c.Code, c.Name, c.Currency, c.Timezone, c.TaxMode)))).AllowAnonymous();
        companies.MapGet("/business-types", () => TypedResults.Ok(Enum.GetValues<BusinessType>().Select(t =>
            new BusinessTypeResponse(t, BusinessTypes.ModuleKeyFor(t), !BusinessTypes.IsAvailable(t))))).AllowAnonymous();

        var branches = endpoints.MapGroup("/api/branches").WithTags("Branches").RequireAuthorization(AuthPolicies.CompanySelected);

        branches.MapGet("/", async (BranchService service, CancellationToken ct) => TypedResults.Ok(await service.ListAsync(ct)));
        branches.MapGet("/{id:guid}", async (Guid id, BranchService service, CancellationToken ct) => (await service.GetAsync(id, ct)).ToHttp());
        branches.MapPost("/", async (SaveBranchRequest request, BranchService service, CancellationToken ct) =>
                (await service.CreateAsync(request, ct)).ToCreated(b => $"/api/branches/{b.Id}"))
            .RequirePermission(TenancyPermissions.BranchesManage);
        branches.MapPut("/{id:guid}", async (Guid id, SaveBranchRequest request, BranchService service, CancellationToken ct) =>
                (await service.UpdateAsync(id, request, ct)).ToHttp())
            .RequirePermission(TenancyPermissions.BranchesManage);
        branches.MapDelete("/{id:guid}", async (Guid id, BranchService service, CancellationToken ct) =>
                (await service.DeleteAsync(id, ct)).ToHttp())
            .RequirePermission(TenancyPermissions.BranchesManage);
        branches.MapPost("/{id:guid}/set-head-office", async (Guid id, BranchService service, CancellationToken ct) =>
                (await service.SetHeadOfficeAsync(id, ct)).ToHttp())
            .RequirePermission(TenancyPermissions.BranchesManage);

        var admin = endpoints.MapGroup("/api/admin").WithTags("Platform admin").RequireAuthorization(AuthPolicies.PlatformAdmin);

        admin.MapGet("/companies", async (string? search, CompanyStatus? status, int? page, int? pageSize,
                PlatformCompanyService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListAsync(search, status, page ?? 1, pageSize ?? 25, ct)));
        admin.MapGet("/companies/{id:guid}", async (Guid id, PlatformCompanyService service, CancellationToken ct) =>
            (await service.GetAsync(id, ct)).ToHttp());
        admin.MapPost("/companies/{id:guid}/suspend", async (Guid id, SuspendCompanyRequest request, PlatformCompanyService service, CancellationToken ct) =>
            (await service.SuspendAsync(id, request, ct)).ToHttp());
        admin.MapPost("/companies/{id:guid}/reactivate", async (Guid id, PlatformCompanyService service, CancellationToken ct) =>
            (await service.ReactivateAsync(id, ct)).ToHttp());
        admin.MapGet("/stats", async (PlatformCompanyService service, CancellationToken ct) => TypedResults.Ok(await service.StatsAsync(ct)));

        return endpoints;
    }
}
