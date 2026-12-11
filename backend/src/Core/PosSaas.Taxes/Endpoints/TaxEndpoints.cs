using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Security;
using PosSaas.Taxes.Application;

namespace PosSaas.Taxes.Endpoints;

internal static class TaxEndpoints
{
    public static IEndpointRouteBuilder MapTaxEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/taxes")
            .WithTags("Tax Master")
            .RequireAuthorization(AuthPolicies.CompanySelected);

        group.MapGet("/", GetAll)
            .WithName("GetTaxes")
            .WithSummary("List company tax masters")
            .WithDescription("Lists tax masters and the version applicable on the requested date.")
            .Produces<IReadOnlyList<TaxMasterResponse>>();
        group.MapGet("/categories", GetCategories)
            .WithName("GetTaxCategories")
            .WithSummary("List company tax categories")
            .Produces<IReadOnlyList<TaxCategoryResponse>>();
        group.MapPost("/categories", CreateCategory)
            .WithName("CreateTaxCategory")
            .WithSummary("Create a company tax category")
            .Produces<TaxCategoryResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/categories/{id:guid}", UpdateCategory)
            .WithName("UpdateTaxCategory")
            .WithSummary("Update a company tax category")
            .Produces<TaxCategoryResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();
        group.MapGet("/{id:guid}", GetById)
            .WithName("GetTaxById")
            .WithSummary("Get a company tax master")
            .Produces<TaxMasterResponse>()
            .Produces(StatusCodes.Status404NotFound);
        group.MapGet("/{id:guid}/versions", GetVersions)
            .WithName("GetTaxRateVersions")
            .WithSummary("List a tax master's rate history")
            .Produces<IReadOnlyList<TaxRateVersionResponse>>()
            .Produces(StatusCodes.Status404NotFound);
        group.MapPost("/", CreateTax)
            .WithName("CreateTax")
            .WithSummary("Create a tax master and its first rate version")
            .Produces<TaxMasterResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id:guid}", UpdateTax)
            .WithName("UpdateTax")
            .WithSummary("Update a tax master or append an effective-dated rate")
            .Produces<TaxMasterResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/calculate", Calculate)
            .WithName("CalculateTax")
            .WithSummary("Calculate tax using the effective rate and component rows")
            .Produces<TaxCalculationResponse>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();
        return endpoints;
    }

    private static async Task<IResult> GetAll(
        DateOnly? asOf, bool includeInactive, ITaxMasterService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetAllAsync(asOf, includeInactive, ct));

    private static async Task<IResult> GetById(
        Guid id, DateOnly? asOf, ITaxMasterService service, CancellationToken ct)
    {
        var tax = await service.GetByIdAsync(id, asOf, ct);
        return tax is null ? TypedResults.NotFound() : TypedResults.Ok(tax);
    }

    private static async Task<IResult> GetVersions(
        Guid id, ITaxMasterService service, CancellationToken ct)
    {
        var versions = await service.GetVersionsAsync(id, ct);
        return versions is null ? TypedResults.NotFound() : TypedResults.Ok(versions);
    }

    private static async Task<IResult> CreateTax(
        CreateTaxMasterRequest request, HttpContext http, ITaxMasterService service, CancellationToken ct)
    {
        var errors = TaxMasterRules.Validate(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var tax = await service.CreateAsync(request, ct);
            return TypedResults.Created($"/api/taxes/{tax.Id}", tax);
        }
        catch (TaxMasterConflictException exception)
        {
            return Problem(StatusCodes.Status409Conflict, "Tax master conflict", exception.Message, http);
        }
        catch (TaxMasterValidationException exception)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid tax master", exception.Message, http);
        }
    }

    private static async Task<IResult> UpdateTax(
        Guid id, UpdateTaxMasterRequest request, HttpContext http, ITaxMasterService service, CancellationToken ct)
    {
        var errors = TaxMasterRules.Validate(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var tax = await service.UpdateAsync(id, request, ct);
            return tax is null ? TypedResults.NotFound() : TypedResults.Ok(tax);
        }
        catch (TaxMasterConflictException exception)
        {
            return Problem(StatusCodes.Status409Conflict, "Tax master conflict", exception.Message, http);
        }
        catch (TaxMasterValidationException exception)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid tax master", exception.Message, http);
        }
    }

    private static async Task<IResult> GetCategories(
        bool includeInactive, ITaxMasterService service, CancellationToken ct) =>
        TypedResults.Ok(await service.GetCategoriesAsync(includeInactive, ct));

    private static async Task<IResult> CreateCategory(
        CreateTaxCategoryRequest request, HttpContext http, ITaxMasterService service, CancellationToken ct)
    {
        var errors = TaxMasterRules.ValidateCategory(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var category = await service.CreateCategoryAsync(request, ct);
            return TypedResults.Created($"/api/taxes/categories/{category.Id}", category);
        }
        catch (TaxMasterConflictException exception)
        {
            return Problem(StatusCodes.Status409Conflict, "Tax category conflict", exception.Message, http);
        }
    }

    private static async Task<IResult> UpdateCategory(
        Guid id,
        UpdateTaxCategoryRequest request,
        ITaxMasterService service,
        CancellationToken ct)
    {
        var errors = TaxMasterRules.ValidateCategory(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        var category = await service.UpdateCategoryAsync(id, request, ct);
        return category is null ? TypedResults.NotFound() : TypedResults.Ok(category);
    }

    private static async Task<IResult> Calculate(
        CalculateTaxRequest request, HttpContext http, ITaxMasterService service, CancellationToken ct)
    {
        var errors = TaxMasterRules.ValidateCalculation(request);
        if (errors.Count != 0) return TypedResults.ValidationProblem(errors);
        try
        {
            var calculation = await service.CalculateAsync(request, ct);
            return calculation is null ? TypedResults.NotFound() : TypedResults.Ok(calculation);
        }
        catch (TaxMasterValidationException exception)
        {
            return Problem(StatusCodes.Status400BadRequest, "Invalid tax calculation", exception.Message, http);
        }
    }

    private static IResult Problem(int status, string title, string detail, HttpContext http) =>
        TypedResults.Problem(statusCode: status, title: title, detail: detail, instance: http.Request.Path);
}
