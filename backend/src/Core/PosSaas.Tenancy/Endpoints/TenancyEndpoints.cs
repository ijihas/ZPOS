// Endpoints: /api/companies (mine, onboarding, reference data), /api/branches, /api/settings (profile, logo, tax, receipt,
// numbering, payment methods), /api/tax/calculate, /api/company-logos, and /api/admin/companies + stats.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Http;
using PosSaas.SharedKernel.Permissions;
using PosSaas.SharedKernel.Security;
using PosSaas.SharedKernel.Storage;
using PosSaas.Tax;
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

        companies.MapPost("/", async (CreateCompanyRequest request, ITenantContext context, OnboardingService onboarding,
            ICompanySessionIssuer sessions, CancellationToken ct) =>
        {
            var created = await onboarding.CreateCompanyAsync(request, context.UserId!.Value, ct);
            if (created.IsFailure) return created.Error.ToProblem();
            var session = await sessions.SignInToCompanyAsync(context.UserId!.Value, created.Value.Id, ct);
            return (IResult)TypedResults.Created($"/api/companies/{created.Value.Id}", new CreateCompanyResponse(created.Value, session));
        });

        // Reference data for the sign-up and create-company forms.
        companies.MapGet("/countries", () => TypedResults.Ok(Countries.All.Select(c => new CountryResponse(
            c.Code, c.Name, c.Currency, c.Timezone, c.TaxMode, c.DialCode, c.PhoneDigits, c.TaxNumberLabel)))).AllowAnonymous();
        companies.MapGet("/industries", () => TypedResults.Ok(Industries.All)).AllowAnonymous();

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

        MapSettings(endpoints);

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

    /// <summary>Settings of the selected company: any member reads them (receipts and payments need them); changing needs settings.company.manage.</summary>
    private static void MapSettings(IEndpointRouteBuilder endpoints)
    {
        const string manage = TenancyPermissions.CompanySettingsManage;
        var settings = endpoints.MapGroup("/api/settings").WithTags("Settings").RequireAuthorization(AuthPolicies.CompanySelected);

        settings.MapGet("/profile", async (CompanySettingsService s, CancellationToken ct) => (await s.GetProfileAsync(ct)).ToHttp());
        settings.MapPut("/profile", async (UpdateCompanyProfileRequest r, CompanySettingsService s, CancellationToken ct) =>
            (await s.UpdateProfileAsync(r, ct)).ToHttp()).RequirePermission(manage);

        settings.MapPost("/logo", async (IFormFile file, CompanySettingsService s, CancellationToken ct) =>
            {
                await using var stream = file.OpenReadStream();
                return (await s.SetLogoAsync(stream, file.Length, ct)).ToHttp();
            })
            .RequirePermission(manage).DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(CompanySettingsService.MaxLogoBytes + 64 * 1024));
        settings.MapDelete("/logo", async (CompanySettingsService s, CancellationToken ct) => (await s.RemoveLogoAsync(ct)).ToHttp())
            .RequirePermission(manage);

        settings.MapGet("/tax", async (CompanySettingsService s, CancellationToken ct) => (await s.GetTaxAsync(ct)).ToHttp());
        settings.MapPut("/tax", async (UpdateTaxSettingsRequest r, CompanySettingsService s, CancellationToken ct) =>
            (await s.UpdateTaxAsync(r, ct)).ToHttp()).RequirePermission(manage);
        settings.MapGet("/india-states", () => TypedResults.Ok(IndiaStates.All));

        settings.MapGet("/receipt", async (CompanySettingsService s, CancellationToken ct) => (await s.GetReceiptAsync(ct)).ToHttp());
        settings.MapPut("/receipt", async (UpdateReceiptSettingsRequest r, CompanySettingsService s, CancellationToken ct) =>
            (await s.UpdateReceiptAsync(r, ct)).ToHttp()).RequirePermission(manage);

        settings.MapGet("/numbering", async (NumberingService s, CancellationToken ct) => TypedResults.Ok(await s.ListAsync(ct)));
        settings.MapPut("/numbering/financial-year", async (UpdateFinancialYearRequest r, NumberingService s, CancellationToken ct) =>
            (await s.UpdateFinancialYearAsync(r, ct)).ToHttp()).RequirePermission(manage);
        settings.MapPut("/numbering/{documentType}", async (string documentType, UpdateNumberingRuleRequest r, NumberingService s, CancellationToken ct) =>
            (await s.UpdateAsync(documentType, r, ct)).ToHttp()).RequirePermission(manage);

        settings.MapGet("/payment-methods", async (bool? activeOnly, PaymentMethodService s, CancellationToken ct) =>
            TypedResults.Ok(await s.ListAsync(activeOnly ?? false, ct)));
        settings.MapPost("/payment-methods", async (SavePaymentMethodRequest r, PaymentMethodService s, CancellationToken ct) =>
            (await s.CreateAsync(r, ct)).ToCreated(m => $"/api/settings/payment-methods/{m.Id}")).RequirePermission(manage);
        settings.MapPut("/payment-methods/{id:guid}", async (Guid id, SavePaymentMethodRequest r, PaymentMethodService s, CancellationToken ct) =>
            (await s.UpdateAsync(id, r, ct)).ToHttp()).RequirePermission(manage);
        settings.MapDelete("/payment-methods/{id:guid}", async (Guid id, PaymentMethodService s, CancellationToken ct) =>
            (await s.DeleteAsync(id, ct)).ToHttp()).RequirePermission(manage);

        endpoints.MapPost("/api/tax/calculate", async (TaxCalculationRequest r, TaxService s, CancellationToken ct) => (await s.CalculateAsync(r, ct)).ToHttp())
            .WithTags("Settings").RequireAuthorization(AuthPolicies.CompanySelected);

        // Logos are public (receipts shared by link show them); names are unguessable and checked against the format.
        endpoints.MapGet("/api/company-logos/{companyId}/{name}", async (string companyId, string name, IFileStorage files, HttpContext http, CancellationToken ct) =>
            {
                if (!Guid.TryParseExact(companyId, "N", out var id) || !LogoFiles.IsValidName(name)) return Results.NotFound();
                if (await files.OpenAsync(LogoFiles.StoragePath(id, name), ct) is not { } stream) return Results.NotFound();
                http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                return Results.Stream(stream, LogoFiles.ContentType(name));
            })
            .WithTags("Settings").AllowAnonymous();
    }
}
