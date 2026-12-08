// Customers of the selected company (spec 5.4): fast search by phone or name, create/edit with addresses, tags and
// a tax number checked against the company's tax mode (GSTIN in India, TRN in the GCC), credit limit, soft delete.
using Microsoft.EntityFrameworkCore;
using PosSaas.Customers.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Tax;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Customers.Application;

public sealed record CustomerAddressDto(Guid? Id, string? Label, string Line, string? City, string? PostalCode, bool IsDefault);

public sealed record CustomerResponse(
    Guid Id, string Name, string Phone, string? AlternatePhone, string? Email, string? TaxNumber, string? StateCode, string? Notes,
    IReadOnlyList<string> Tags, string? PreferredLanguage, decimal? CreditLimit, decimal Balance, decimal? AvailableCredit,
    IReadOnlyList<CustomerAddressDto> Addresses, DateTime CreatedAt);

public sealed record CustomerListItem(Guid Id, string Name, string Phone, string? Email, IReadOnlyList<string> Tags, decimal Balance, decimal? CreditLimit);

public sealed record CustomerPage(IReadOnlyList<CustomerListItem> Items, int Total, int Page, int PageSize);

public sealed record SaveCustomerRequest(
    string Name, string Phone, string? AlternatePhone = null, string? Email = null, string? TaxNumber = null, string? StateCode = null,
    string? Notes = null, IReadOnlyList<string>? Tags = null, string? PreferredLanguage = null, IReadOnlyList<CustomerAddressDto>? Addresses = null);

public sealed record UpdateCreditLimitRequest(decimal? CreditLimit);

public sealed class CustomerService(AppDbContext db, ITenantContext context, IAuditLog audit)
{
    public const int MaxTags = 10;
    public const int MaxTagLength = 32;
    public const int MaxAddresses = 5;
    public const int MaxPageSize = 100;

    public static readonly Error NotFound = Error.NotFound("customer.not_found", "Customer not found.");
    public static readonly Error PhoneTaken = Error.Conflict("customer.phone_taken", "Another customer already has this phone number.");
    public static readonly Error HasBalance = Error.Conflict("customer.has_balance", "A customer with an outstanding or advance balance cannot be deleted.");

    /// <summary>
    /// Search by phone (when the term has 3+ digits: matches anywhere in the number) or name (contains, any case).
    /// Optional tag filter. Ordered by name.
    /// </summary>
    public async Task<CustomerPage> SearchAsync(string? search, string? tag, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var query = db.Set<Customer>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (CustomerPhones.SearchDigits(term) is { } digits)
                query = query.Where(c => c.Phone.Contains(digits) || (c.AlternatePhone != null && c.AlternatePhone.Contains(digits)));
            else
            {
                var pattern = $"%{EscapeLike(term)}%";
                query = query.Where(c => EF.Functions.ILike(c.Name, pattern, "\\") || (c.Email != null && EF.Functions.ILike(c.Email, pattern, "\\")));
            }
        }
        if (!string.IsNullOrWhiteSpace(tag)) query = query.Where(c => c.Tags.Contains(tag.Trim().ToLowerInvariant()));

        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.Name).ThenBy(c => c.Phone).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CustomerListItem(c.Id, c.Name, c.Phone, c.Email, c.Tags, c.Balance, c.CreditLimit))
            .ToListAsync(ct);
        return new CustomerPage(items, total, page, pageSize);
    }

    /// <summary>Exact phone match for the POS ("is this a known customer?").</summary>
    public async Task<Result<CustomerResponse>> LookupByPhoneAsync(string phone, CancellationToken ct) =>
        CustomerPhones.Normalize(phone) is { } normalized && await Load().FirstOrDefaultAsync(c => c.Phone == normalized, ct) is { } customer
            ? ToResponse(customer)
            : NotFound;

    public async Task<Result<CustomerResponse>> GetAsync(Guid id, CancellationToken ct) =>
        await Load().FirstOrDefaultAsync(c => c.Id == id, ct) is { } customer ? ToResponse(customer) : NotFound;

    /// <summary>Distinct tags in use, for the filter chips.</summary>
    public async Task<List<string>> TagsAsync(CancellationToken ct) =>
        await db.Set<Customer>().SelectMany(c => c.Tags).Distinct().OrderBy(t => t).Take(200).ToListAsync(ct);

    public async Task<Result<CustomerResponse>> CreateAsync(SaveCustomerRequest request, CancellationToken ct)
    {
        var regime = await RegimeAsync(ct);
        if (Validate(request, regime) is { } invalid) return invalid;
        var phone = CustomerPhones.Normalize(request.Phone)!;
        if (await db.Set<Customer>().AnyAsync(c => c.Phone == phone, ct)) return PhoneTaken;

        var customer = new Customer();
        Apply(customer, request, phone);
        db.Add(customer);
        audit.Record(AuditActions.CustomerCreated, nameof(Customer), customer.Id, new { customer.Name, customer.Phone });
        await db.SaveChangesAsync(ct);
        return ToResponse(customer);
    }

    public async Task<Result<CustomerResponse>> UpdateAsync(Guid id, SaveCustomerRequest request, CancellationToken ct)
    {
        var regime = await RegimeAsync(ct);
        if (Validate(request, regime) is { } invalid) return invalid;
        if (await Load().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } customer) return NotFound;
        var phone = CustomerPhones.Normalize(request.Phone)!;
        if (phone != customer.Phone && await db.Set<Customer>().AnyAsync(c => c.Phone == phone && c.Id != id, ct)) return PhoneTaken;

        var before = new { customer.Name, customer.Phone, customer.TaxNumber };
        Apply(customer, request, phone);
        audit.Record(AuditActions.CustomerUpdated, nameof(Customer), customer.Id, new { before, after = new { customer.Name, customer.Phone, customer.TaxNumber } });
        await db.SaveChangesAsync(ct);
        return ToResponse(customer);
    }

    public async Task<Result<CustomerResponse>> UpdateCreditLimitAsync(Guid id, UpdateCreditLimitRequest request, CancellationToken ct)
    {
        if (request.CreditLimit is < 0 or > 999_999_999m || (request.CreditLimit is { } l && decimal.Round(l, 2) != l))
            return new ValidationErrors().Add("creditLimit", "validation.invalid_value").ToError()!;
        if (await Load().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } customer) return NotFound;

        var before = customer.CreditLimit;
        customer.CreditLimit = request.CreditLimit;
        audit.Record(AuditActions.CustomerCreditLimitChanged, nameof(Customer), customer.Id, new { before, after = customer.CreditLimit });
        await db.SaveChangesAsync(ct);
        return ToResponse(customer);
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await Load().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } customer) return NotFound;
        if (customer.Balance != 0) return HasBalance;

        db.Remove(customer); // soft delete; frees the phone number for a new customer
        foreach (var address in customer.Addresses.ToList()) db.Remove(address);
        audit.Record(AuditActions.CustomerDeleted, nameof(Customer), customer.Id, new { customer.Name, customer.Phone });
        await db.SaveChangesAsync(ct);
        return Result.Success();
    }

    private IQueryable<Customer> Load() => db.Set<Customer>().Include(c => c.Addresses);

    private static void Apply(Customer customer, SaveCustomerRequest r, string phone)
    {
        customer.Name = r.Name.Trim();
        customer.Phone = phone;
        customer.AlternatePhone = CustomerPhones.Normalize(r.AlternatePhone);
        customer.Email = Blank(r.Email)?.ToLowerInvariant();
        customer.TaxNumber = Blank(r.TaxNumber)?.ToUpperInvariant();
        customer.StateCode = TaxNumbers.StateOfGstin(customer.TaxNumber) ?? Blank(r.StateCode);
        customer.Notes = Blank(r.Notes);
        customer.Tags = NormalizeTags(r.Tags);
        customer.PreferredLanguage = Blank(r.PreferredLanguage);

        // Addresses: keep the ids sent back, add new ones, drop (soft delete) the missing ones; at most one default.
        var wanted = (r.Addresses ?? []).ToList();
        foreach (var gone in customer.Addresses.Where(a => wanted.All(w => w.Id != a.Id)).ToList()) customer.Addresses.Remove(gone);
        var defaultIndex = wanted.FindIndex(a => a.IsDefault) is var i and >= 0 ? i : 0;
        for (var index = 0; index < wanted.Count; index++)
        {
            var w = wanted[index];
            var address = customer.Addresses.FirstOrDefault(a => w.Id is not null && a.Id == w.Id);
            if (address is null)
            {
                address = new CustomerAddress { CustomerId = customer.Id };
                customer.Addresses.Add(address);
            }
            address.Label = Blank(w.Label);
            address.Line = w.Line.Trim();
            address.City = Blank(w.City);
            address.PostalCode = Blank(w.PostalCode);
            address.IsDefault = index == defaultIndex;
        }
    }

    private static List<string> NormalizeTags(IReadOnlyList<string>? tags) =>
        (tags ?? []).Select(t => t.Trim().ToLowerInvariant()).Where(t => t.Length > 0).Distinct().ToList();

    private static Error? Validate(SaveCustomerRequest r, TaxRegime regime)
    {
        var errors = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(r.Name), "name", "validation.required")
            .AddIf(r.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(string.IsNullOrWhiteSpace(r.Phone), "phone", "validation.required")
            .AddIf(!string.IsNullOrWhiteSpace(r.Phone) && CustomerPhones.Normalize(r.Phone) is null, "phone", "validation.phone")
            .AddIf(!string.IsNullOrWhiteSpace(r.AlternatePhone) && CustomerPhones.Normalize(r.AlternatePhone) is null, "alternatePhone", "validation.phone")
            .AddIf(Blank(r.Email) is { } e && !IsEmail(e), "email", "validation.email")
            .AddIf(Blank(r.TaxNumber) is { } tax && regime != TaxRegime.None && !TaxNumbers.IsValidFor(regime, tax), "taxNumber", "validation.tax_number")
            .AddIf(Blank(r.TaxNumber)?.Length > 32, "taxNumber", "validation.too_long")
            .AddIf(Blank(r.StateCode) is { } s && !IndiaStates.IsKnown(s), "stateCode", "validation.invalid_value")
            .AddIf(r.Notes?.Length > 2000, "notes", "validation.too_long")
            .AddIf(Blank(r.PreferredLanguage) is { } l && !Languages.Supported.Contains(l), "preferredLanguage", "validation.invalid_value")
            .AddIf(NormalizeTags(r.Tags).Count > MaxTags, "tags", "validation.too_many")
            .AddIf(NormalizeTags(r.Tags).Any(t => t.Length > MaxTagLength), "tags", "validation.too_long")
            .AddIf((r.Addresses?.Count ?? 0) > MaxAddresses, "addresses", "validation.too_many");
        for (var i = 0; i < (r.Addresses?.Count ?? 0); i++)
        {
            var a = r.Addresses![i];
            errors.AddIf(string.IsNullOrWhiteSpace(a.Line), $"addresses[{i}].line", "validation.required")
                .AddIf(a.Line?.Trim().Length > 500, $"addresses[{i}].line", "validation.too_long")
                .AddIf(a.Label?.Trim().Length > 50, $"addresses[{i}].label", "validation.too_long")
                .AddIf(a.City?.Trim().Length > 100, $"addresses[{i}].city", "validation.too_long")
                .AddIf(a.PostalCode?.Trim().Length > 16, $"addresses[{i}].postalCode", "validation.too_long");
        }
        return errors.ToError();
    }

    private async Task<TaxRegime> RegimeAsync(CancellationToken ct) =>
        (await db.Set<Company>().Where(c => c.Id == context.TenantId).Select(c => c.TaxMode).FirstOrDefaultAsync(ct)).ToRegime();

    private static CustomerResponse ToResponse(Customer c)
    {
        var credit = CustomerLedger.Credit(c.Id, c.Balance, c.CreditLimit);
        return new CustomerResponse(c.Id, c.Name, c.Phone, c.AlternatePhone, c.Email, c.TaxNumber, c.StateCode, c.Notes, c.Tags,
            c.PreferredLanguage, c.CreditLimit, c.Balance, credit.Available,
            c.Addresses.Where(a => !a.IsDeleted).OrderByDescending(a => a.IsDefault).ThenBy(a => a.CreatedAt)
                .Select(a => new CustomerAddressDto(a.Id, a.Label, a.Line, a.City, a.PostalCode, a.IsDefault)).ToList(),
            c.CreatedAt);
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static bool IsEmail(string value) => value.Length <= 256 && System.Net.Mail.MailAddress.TryCreate(value, out var a) && a.Address == value;
}
