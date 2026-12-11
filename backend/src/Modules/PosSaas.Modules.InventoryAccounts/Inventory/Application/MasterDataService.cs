// Small masters of the inventory (spec 5.12): categories (with a parent and active status), brands and suppliers (contact, tax number, opening balance,
// payment terms). Suppliers get a code SUP-000001 when none is given; their balance moves with posted purchases.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Modules.InventoryAccounts.Inventory.Domain;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Numbering;
using PosSaas.Tax;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Modules.InventoryAccounts.Inventory.Application;

public sealed record CategoryResponse(Guid Id, string Name, string? NameAr, int ItemCount, Guid? ParentId, string? ParentName, bool IsActive);

public sealed record SaveCategoryRequest(string Name, string? NameAr = null, Guid? ParentId = null, bool IsActive = true);

public sealed record BrandResponse(Guid Id, string Name, int ItemCount);

public sealed record SaveBrandRequest(string Name);

public sealed record SupplierResponse(
    Guid Id, string Code, string Name, string? ContactPerson, string? Phone, string? Email, string? Address, string? TaxNumber,
    string? StateCode, int PaymentTermsDays, decimal OpeningBalance, decimal Balance, bool IsActive);

public sealed record SaveSupplierRequest(
    string Name, string? Code = null, string? ContactPerson = null, string? Phone = null, string? Email = null, string? Address = null,
    string? TaxNumber = null, string? StateCode = null, int PaymentTermsDays = 0, decimal OpeningBalance = 0, bool IsActive = true);

public sealed class MasterDataService(AppDbContext db, ITenantContext context, IAuditLog audit, IDocumentNumbers numbers)
{
    public const string SupplierCodeDocumentType = "inventory.supplier";

    public static readonly Error CategoryNotFound = Error.NotFound("category.not_found", "Category not found.");
    public static readonly Error BrandNotFound = Error.NotFound("brand.not_found", "Brand not found.");
    public static readonly Error SupplierNotFound = Error.NotFound("supplier.not_found", "Supplier not found.");
    public static readonly Error NameTaken = Error.Conflict("master.name_taken", "Another entry already has this name.");
    public static readonly Error SupplierCodeTaken = Error.Conflict("supplier.code_taken", "Another supplier already uses this code.");
    public static readonly Error InUse = Error.Conflict("master.in_use", "This is used by items. Move them first.");
    public static readonly Error CategoryHasChildren = Error.Conflict("category.has_children", "This category has sub-categories. Move them first.");
    public static readonly Error SupplierInUse = Error.Conflict("supplier.in_use", "This supplier has documents. Mark it inactive instead.");

    // ---- Categories -------------------------------------------------------------------------------------------------

    public async Task<List<CategoryResponse>> CategoriesAsync(CancellationToken ct) =>
        await db.Set<Category>().OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.NameAr, db.Set<Item>().Count(i => i.CategoryId == c.Id), c.ParentId,
                db.Set<Category>().Where(p => p.Id == c.ParentId).Select(p => p.Name).FirstOrDefault(), c.IsActive))
            .ToListAsync(ct);

    public async Task<Result<CategoryResponse>> SaveCategoryAsync(Guid? id, SaveCategoryRequest r, CancellationToken ct)
    {
        var name = r.Name?.Trim() ?? string.Empty;
        if (new ValidationErrors().AddIf(name.Length == 0, "name", "validation.required").AddIf(name.Length > 100, "name", "validation.too_long")
                .AddIf(r.NameAr?.Trim().Length > 100, "nameAr", "validation.too_long").ToError() is { } invalid) return invalid;
        if (await db.Set<Category>().AnyAsync(c => c.Name.ToLower() == name.ToLower() && c.Id != id, ct)) return NameTaken;

        var category = id is null ? new Category() : await db.Set<Category>().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null) return CategoryNotFound;

        // The parent must exist and must not be this category or one of its own sub-categories.
        string? parentName = null;
        if (r.ParentId is { } parentId)
        {
            var parents = await db.Set<Category>().Select(c => new { c.Id, c.ParentId, c.Name }).ToDictionaryAsync(c => c.Id, ct);
            if (!parents.TryGetValue(parentId, out var parent))
                return new ValidationErrors().Add("parentId", "validation.invalid_value").ToError()!;
            for (Guid? walk = parentId; walk is { } w; walk = parents.GetValueOrDefault(w)?.ParentId)
                if (w == category.Id) return new ValidationErrors().Add("parentId", "validation.category_cycle").ToError()!;
            parentName = parent.Name;
        }

        if (id is null) db.Add(category);
        category.Name = name;
        category.NameAr = string.IsNullOrWhiteSpace(r.NameAr) ? null : r.NameAr.Trim();
        category.ParentId = r.ParentId;
        category.IsActive = r.IsActive;
        await db.SaveChangesAsync(ct);
        return new CategoryResponse(category.Id, category.Name, category.NameAr, await db.Set<Item>().CountAsync(i => i.CategoryId == category.Id, ct),
            category.ParentId, parentName, category.IsActive);
    }

    public async Task<Result> DeleteCategoryAsync(Guid id, CancellationToken ct)
    {
        if (await db.Set<Category>().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } category) return CategoryNotFound;
        if (await db.Set<Item>().AnyAsync(i => i.CategoryId == id, ct)) return InUse;
        if (await db.Set<Category>().AnyAsync(c => c.ParentId == id, ct)) return CategoryHasChildren;
        db.Remove(category);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    // ---- Brands -----------------------------------------------------------------------------------------------------

    public async Task<List<BrandResponse>> BrandsAsync(CancellationToken ct) =>
        await db.Set<Brand>().OrderBy(b => b.Name)
            .Select(b => new BrandResponse(b.Id, b.Name, db.Set<Item>().Count(i => i.BrandId == b.Id)))
            .ToListAsync(ct);

    public async Task<Result<BrandResponse>> SaveBrandAsync(Guid? id, SaveBrandRequest r, CancellationToken ct)
    {
        var name = r.Name?.Trim() ?? string.Empty;
        if (new ValidationErrors().AddIf(name.Length == 0, "name", "validation.required").AddIf(name.Length > 100, "name", "validation.too_long")
                .ToError() is { } invalid) return invalid;
        if (await db.Set<Brand>().AnyAsync(b => b.Name.ToLower() == name.ToLower() && b.Id != id, ct)) return NameTaken;

        var brand = id is null ? new Brand() : await db.Set<Brand>().FirstOrDefaultAsync(b => b.Id == id, ct);
        if (brand is null) return BrandNotFound;
        if (id is null) db.Add(brand);
        brand.Name = name;
        await db.SaveChangesAsync(ct);
        return new BrandResponse(brand.Id, brand.Name, await db.Set<Item>().CountAsync(i => i.BrandId == brand.Id, ct));
    }

    public async Task<Result> DeleteBrandAsync(Guid id, CancellationToken ct)
    {
        if (await db.Set<Brand>().FirstOrDefaultAsync(b => b.Id == id, ct) is not { } brand) return BrandNotFound;
        if (await db.Set<Item>().AnyAsync(i => i.BrandId == id, ct)) return InUse;
        db.Remove(brand);
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    // ---- Suppliers --------------------------------------------------------------------------------------------------

    /// <summary>Search by name, code, phone or tax number (Figma "Select Supplier").</summary>
    public async Task<List<SupplierResponse>> SuppliersAsync(string? search, bool? active, CancellationToken ct)
    {
        var query = db.Set<Supplier>().AsQueryable();
        if (active is { } a) query = query.Where(s => s.IsActive == a);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var pattern = $"%{term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";
            query = query.Where(s => EF.Functions.ILike(s.Name, pattern, "\\") || EF.Functions.ILike(s.Code, pattern, "\\")
                || (s.Phone != null && EF.Functions.ILike(s.Phone, pattern, "\\")) || (s.TaxNumber != null && EF.Functions.ILike(s.TaxNumber, pattern, "\\")));
        }
        return (await query.OrderBy(s => s.Name).Take(200).ToListAsync(ct)).Select(ToResponse).ToList();
    }

    public async Task<Result<SupplierResponse>> SupplierAsync(Guid id, CancellationToken ct) =>
        await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == id, ct) is { } supplier ? ToResponse(supplier) : SupplierNotFound;

    public async Task<Result<SupplierResponse>> SaveSupplierAsync(Guid? id, SaveSupplierRequest r, CancellationToken ct)
    {
        var regime = (await db.Set<Company>().Where(c => c.Id == context.TenantId).Select(c => c.TaxMode).FirstAsync(ct)).ToRegime();
        var tax = Blank(r.TaxNumber)?.ToUpperInvariant();
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(r.Name), "name", "validation.required")
            .AddIf(r.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(Blank(r.Code) is { } requested && (requested.Length > 40 || requested.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('-' or '_'))), "code", "validation.invalid_value")
            .AddIf(r.ContactPerson?.Trim().Length > 200, "contactPerson", "validation.too_long")
            .AddIf(r.Phone?.Trim().Length > 32, "phone", "validation.too_long")
            .AddIf(Blank(r.Email) is { } email && !System.Net.Mail.MailAddress.TryCreate(email, out _), "email", "validation.email")
            .AddIf(r.Address?.Trim().Length > 500, "address", "validation.too_long")
            .AddIf(tax is not null && regime != TaxRegime.None && !TaxNumbers.IsValidFor(regime, tax), "taxNumber", "validation.tax_number")
            .AddIf(Blank(r.StateCode) is { } state && !IndiaStates.IsKnown(state), "stateCode", "validation.invalid_value")
            .AddIf(r.PaymentTermsDays is < 0 or > 365, "paymentTermsDays", "validation.invalid_value")
            .AddIf(decimal.Round(r.OpeningBalance, 2) != r.OpeningBalance, "openingBalance", "validation.invalid_value");
        if (errors.ToError() is { } invalid) return invalid;

        Supplier? supplier;
        if (id is null)
        {
            var code = Blank(r.Code)?.ToUpperInvariant()
                ?? await numbers.NextAsync(await db.Set<Branch>().Where(b => b.IsHeadOffice).Select(b => b.Id).FirstAsync(ct), SupplierCodeDocumentType, DateTime.UtcNow, ct);
            if (await db.Set<Supplier>().AnyAsync(s => s.Code == code, ct)) return SupplierCodeTaken;
            supplier = new Supplier { Code = code, OpeningBalance = r.OpeningBalance, Balance = r.OpeningBalance };
            db.Add(supplier);
        }
        else
        {
            supplier = await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == id, ct);
            if (supplier is null) return SupplierNotFound;
            var code = Blank(r.Code)?.ToUpperInvariant() ?? supplier.Code;
            if (code != supplier.Code && await db.Set<Supplier>().AnyAsync(s => s.Code == code && s.Id != id, ct)) return SupplierCodeTaken;
            supplier.Code = code;
            // Changing the opening balance moves the running balance by the difference.
            supplier.Balance += r.OpeningBalance - supplier.OpeningBalance;
            supplier.OpeningBalance = r.OpeningBalance;
        }

        supplier.Name = r.Name.Trim();
        supplier.ContactPerson = Blank(r.ContactPerson);
        supplier.Phone = Blank(r.Phone);
        supplier.Email = Blank(r.Email)?.ToLowerInvariant();
        supplier.Address = Blank(r.Address);
        supplier.TaxNumber = tax;
        supplier.StateCode = TaxNumbers.StateOfGstin(tax) ?? Blank(r.StateCode);
        supplier.PaymentTermsDays = r.PaymentTermsDays;
        supplier.IsActive = r.IsActive;
        audit.Record(id is null ? AuditActions.SupplierCreated : AuditActions.SupplierUpdated, nameof(Supplier), supplier.Id,
            new { supplier.Code, supplier.Name, supplier.OpeningBalance });
        await db.SaveChangesAsync(ct);
        return ToResponse(supplier);
    }

    public async Task<Result> DeleteSupplierAsync(Guid id, CancellationToken ct)
    {
        if (await db.Set<Supplier>().FirstOrDefaultAsync(s => s.Id == id, ct) is not { } supplier) return SupplierNotFound;
        if (await db.Set<PurchaseInvoice>().AnyAsync(p => p.SupplierId == id, ct) || await db.Set<PurchaseOrder>().AnyAsync(p => p.SupplierId == id, ct)
            || await db.Set<PurchaseReturn>().AnyAsync(p => p.SupplierId == id, ct)) return SupplierInUse;
        db.Remove(supplier);
        audit.Record(AuditActions.SupplierDeleted, nameof(Supplier), supplier.Id, new { supplier.Code, supplier.Name });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    internal static SupplierResponse ToResponse(Supplier s) => new(s.Id, s.Code, s.Name, s.ContactPerson, s.Phone, s.Email, s.Address, s.TaxNumber,
        s.StateCode, s.PaymentTermsDays, s.OpeningBalance, s.Balance, s.IsActive);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
