// Company settings for the selected company (spec 5.1, 5.2, 5.8): business profile, logo, tax and receipt settings.
// Every change is audited.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Storage;
using PosSaas.Tax;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Tenancy.Application;

public sealed record CompanyProfileResponse(
    Guid Id, string Name, string Code, string? Industry, string Country, string Currency, string Timezone, string DefaultLanguage,
    string? Address, string? Phone, string? Email, string? TaxRegistrationNo, string? StateCode, string? LogoUrl);

public sealed record UpdateCompanyProfileRequest(
    string Name, string? Industry, string? Currency, string? Timezone, string? DefaultLanguage,
    string? Address, string? Phone, string? Email, string? TaxRegistrationNo, string? StateCode);

public sealed record TaxSettingsResponse(
    TaxMode TaxMode,
    // The regime the country uses when registered (the only alternative to None).
    TaxMode RegisteredTaxMode,
    bool PricesIncludeTax,
    decimal DefaultTaxRate,
    // Rates offered when registered: GST slabs (India) or the country's VAT rate and 0 (GCC), whatever the current mode.
    decimal[] AllowedRates,
    string? StateCode,
    string? TaxRegistrationNo,
    string TaxNumberLabel);

public sealed record UpdateTaxSettingsRequest(TaxMode TaxMode, bool PricesIncludeTax, decimal DefaultTaxRate);

public sealed record ReceiptSettingsResponse(string? Header, string? Footer, bool ShowLogo, bool ShowTaxBreakdown, bool Bilingual);

public sealed record UpdateReceiptSettingsRequest(string? Header, string? Footer, bool ShowLogo, bool ShowTaxBreakdown, bool Bilingual);

public sealed class CompanySettingsService(AppDbContext db, ITenantContext context, IAuditLog audit, IFileStorage files)
{
    public const int MaxLogoBytes = 512 * 1024;

    public static readonly Error CompanyNotFound = Error.NotFound("company.not_found", "Company not found.");
    public static readonly Error LogoInvalid = Error.Validation(new Dictionary<string, string[]> { ["file"] = ["validation.logo_format"] });
    public static readonly Error LogoTooLarge = Error.Validation(new Dictionary<string, string[]> { ["file"] = ["validation.logo_too_large"] });

    // ---- Profile ---------------------------------------------------------------------------------------------

    public async Task<Result<CompanyProfileResponse>> GetProfileAsync(CancellationToken ct) =>
        await CompanyAsync(ct) is { } company ? ToProfile(company) : CompanyNotFound;

    public async Task<Result<CompanyProfileResponse>> UpdateProfileAsync(UpdateCompanyProfileRequest request, CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        if (ValidateProfile(request, company) is { } invalid) return invalid;

        var before = ToProfile(company);
        company.Name = request.Name.Trim();
        company.Industry = Blank(request.Industry);
        company.Currency = (Blank(request.Currency) ?? company.Currency).ToUpperInvariant();
        company.Timezone = Blank(request.Timezone) ?? company.Timezone;
        company.DefaultLanguage = Blank(request.DefaultLanguage) ?? company.DefaultLanguage;
        company.Address = Blank(request.Address);
        company.Phone = Blank(request.Phone);
        company.Email = Blank(request.Email)?.ToLowerInvariant();
        company.TaxRegistrationNo = Blank(request.TaxRegistrationNo)?.ToUpperInvariant();
        // India: the state comes from the GSTIN when one is given.
        company.StateCode = company.Country == "IN" ? TaxNumbers.StateOfGstin(company.TaxRegistrationNo) ?? Blank(request.StateCode) : null;

        var after = ToProfile(company);
        audit.Record(AuditActions.CompanyProfileUpdated, nameof(Company), company.Id, new { before, after });
        await db.SaveChangesAsync(ct);
        return after;
    }

    private static Error? ValidateProfile(UpdateCompanyProfileRequest r, Company company)
    {
        var regime = company.TaxMode.ToRegime();
        var tax = Blank(r.TaxRegistrationNo);
        return new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(r.Name), "name", "validation.required")
            .AddIf(r.Name?.Trim().Length > 200, "name", "validation.too_long")
            .AddIf(Blank(r.Industry) is { } industry && !Industries.IsKnown(industry), "industry", "validation.invalid_value")
            .AddIf(Blank(r.Currency) is { } c && !(c.Length == 3 && c.All(char.IsAsciiLetter)), "currency", "validation.invalid_value")
            .AddIf(Blank(r.Timezone) is { } tz && !TimeZoneInfo.TryFindSystemTimeZoneById(tz, out _), "timezone", "validation.invalid_value")
            .AddIf(Blank(r.DefaultLanguage) is { } l && !Languages.Supported.Contains(l), "defaultLanguage", "validation.invalid_value")
            .AddIf(r.Address?.Trim().Length > 500, "address", "validation.too_long")
            .AddIf(r.Phone?.Trim().Length > 32, "phone", "validation.too_long")
            .AddIf(Blank(r.Email) is { } e && !IsEmail(e), "email", "validation.email")
            .AddIf(tax is not null && regime != TaxRegime.None && !TaxNumbers.IsValidFor(regime, tax), "taxRegistrationNo", "validation.tax_number")
            .AddIf(tax?.Length > 32, "taxRegistrationNo", "validation.too_long")
            .AddIf(company.Country == "IN" && Blank(r.StateCode) is { } s && !IndiaStates.IsKnown(s), "stateCode", "validation.invalid_value")
            .ToError();
    }

    // ---- Logo ------------------------------------------------------------------------------------------------

    /// <summary>Stores a PNG, JPEG or WebP logo (≤ 512 KB, checked by its bytes, not its name) and replaces the old one.</summary>
    public async Task<Result<CompanyProfileResponse>> SetLogoAsync(Stream content, long length, CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        if (length > MaxLogoBytes) return LogoTooLarge;

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxLogoBytes) return LogoTooLarge;
        if (LogoFiles.ExtensionOf(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)) is not { } extension) return LogoInvalid;

        var name = $"{Guid.CreateVersion7():N}.{extension}";
        buffer.Position = 0;
        await files.SaveAsync(LogoFiles.StoragePath(company.Id, name), buffer, ct);

        var old = company.LogoUrl;
        company.LogoUrl = LogoFiles.Url(company.Id, name);
        audit.Record(AuditActions.CompanyLogoChanged, nameof(Company), company.Id, new { logo = company.LogoUrl });
        await db.SaveChangesAsync(ct);
        await DeleteStoredLogoAsync(company.Id, old, ct);
        return ToProfile(company);
    }

    public async Task<Result<CompanyProfileResponse>> RemoveLogoAsync(CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        var old = company.LogoUrl;
        if (old is null) return ToProfile(company);

        company.LogoUrl = null;
        audit.Record(AuditActions.CompanyLogoChanged, nameof(Company), company.Id, new { logo = (string?)null });
        await db.SaveChangesAsync(ct);
        await DeleteStoredLogoAsync(company.Id, old, ct);
        return ToProfile(company);
    }

    private Task DeleteStoredLogoAsync(Guid companyId, string? url, CancellationToken ct) =>
        LogoFiles.NameFromUrl(companyId, url) is { } name ? files.DeleteAsync(LogoFiles.StoragePath(companyId, name), ct) : Task.CompletedTask;

    // ---- Tax -------------------------------------------------------------------------------------------------

    public async Task<Result<TaxSettingsResponse>> GetTaxAsync(CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        return ToTax(company, await SettingsAsync(company, ct));
    }

    public async Task<Result<TaxSettingsResponse>> UpdateTaxAsync(UpdateTaxSettingsRequest request, CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        var registered = CompanyDefaults.RegisteredTaxMode(company.Country);
        var errors = new ValidationErrors()
            .AddIf(request.TaxMode != TaxMode.None && request.TaxMode != registered, "taxMode", "validation.invalid_value")
            .AddIf(!AllowedRates(request.TaxMode, company.Country).Contains(request.DefaultTaxRate) && request.TaxMode != TaxMode.None,
                "defaultTaxRate", "validation.tax_rate");
        if (errors.ToError() is { } invalid) return invalid;

        var settings = await SettingsAsync(company, ct);
        var before = ToTax(company, settings);
        company.TaxMode = request.TaxMode;
        settings.PricesIncludeTax = request.PricesIncludeTax;
        settings.DefaultTaxRate = request.TaxMode == TaxMode.None ? 0m : request.DefaultTaxRate;

        var after = ToTax(company, settings);
        audit.Record(AuditActions.TaxSettingsChanged, nameof(CompanySettings), settings.Id, new { before, after });
        await db.SaveChangesAsync(ct);
        return after;
    }

    /// <summary>GST slabs in India; in the GCC the country's VAT rate (standard) or 0 (zero-rated / exempt).</summary>
    public static decimal[] AllowedRates(TaxMode mode, string country) => mode switch
    {
        TaxMode.IndiaGST => GstRates.Standard,
        TaxMode.GCCVAT => VatRates.For(country) > 0 ? [0m, VatRates.For(country)] : [0m],
        _ => [],
    };

    // ---- Receipt ---------------------------------------------------------------------------------------------

    public async Task<Result<ReceiptSettingsResponse>> GetReceiptAsync(CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        return ToReceipt(await SettingsAsync(company, ct));
    }

    public async Task<Result<ReceiptSettingsResponse>> UpdateReceiptAsync(UpdateReceiptSettingsRequest request, CancellationToken ct)
    {
        if (await CompanyAsync(ct) is not { } company) return CompanyNotFound;
        var errors = new ValidationErrors()
            .AddIf(request.Header?.Trim().Length > 500, "header", "validation.too_long")
            .AddIf(request.Footer?.Trim().Length > 500, "footer", "validation.too_long");
        if (errors.ToError() is { } invalid) return invalid;

        var settings = await SettingsAsync(company, ct);
        settings.ReceiptHeader = Blank(request.Header);
        settings.ReceiptFooter = Blank(request.Footer);
        settings.ReceiptShowLogo = request.ShowLogo;
        settings.ReceiptShowTaxBreakdown = request.ShowTaxBreakdown;
        settings.ReceiptBilingual = request.Bilingual;
        audit.Record(AuditActions.ReceiptSettingsChanged, nameof(CompanySettings), settings.Id, ToReceipt(settings));
        await db.SaveChangesAsync(ct);
        return ToReceipt(settings);
    }

    // ---- Shared ----------------------------------------------------------------------------------------------

    private Task<Company?> CompanyAsync(CancellationToken ct) => db.Set<Company>().FirstOrDefaultAsync(c => c.Id == context.TenantId, ct);

    /// <summary>The company's settings row; created from the defaults if it is missing.</summary>
    internal async Task<CompanySettings> SettingsAsync(Company company, CancellationToken ct)
    {
        if (await db.Set<CompanySettings>().FirstOrDefaultAsync(ct) is { } settings) return settings;
        settings = CompanyDefaults.Settings(company);
        db.Add(settings);
        return settings;
    }

    private static CompanyProfileResponse ToProfile(Company c) => new(c.Id, c.Name, c.Code, c.Industry, c.Country, c.Currency, c.Timezone,
        c.DefaultLanguage, c.Address, c.Phone, c.Email, c.TaxRegistrationNo, c.StateCode, c.LogoUrl);

    private static TaxSettingsResponse ToTax(Company c, CompanySettings s) => new(c.TaxMode, CompanyDefaults.RegisteredTaxMode(c.Country),
        s.PricesIncludeTax, s.DefaultTaxRate, AllowedRates(CompanyDefaults.RegisteredTaxMode(c.Country), c.Country), c.StateCode, c.TaxRegistrationNo,
        Countries.Find(c.Country)?.TaxNumberLabel ?? "TRN");

    private static ReceiptSettingsResponse ToReceipt(CompanySettings s) =>
        new(s.ReceiptHeader, s.ReceiptFooter, s.ReceiptShowLogo, s.ReceiptShowTaxBreakdown, s.ReceiptBilingual);

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsEmail(string value) => value.Length <= 256 && System.Net.Mail.MailAddress.TryCreate(value, out var a) && a.Address == value;
}

/// <summary>Where logos are stored and served: tenancy/logos/{companyId}/{name}, served at /api/company-logos/{companyId}/{name}.</summary>
public static class LogoFiles
{
    public static string StoragePath(Guid companyId, string name) => $"logos/{companyId:N}/{name}";

    public static string Url(Guid companyId, string name) => $"/api/company-logos/{companyId:N}/{name}";

    /// <summary>Only names this service generates: 32 hex characters and a known extension.</summary>
    public static bool IsValidName(string name) =>
        name.Length is > 33 and < 40 && name[..32].All(char.IsAsciiHexDigitLower) && name[32] == '.' && ContentType(name) is not null;

    public static string? NameFromUrl(Guid companyId, string? url)
    {
        var prefix = Url(companyId, string.Empty);
        return url is not null && url.StartsWith(prefix, StringComparison.Ordinal) && IsValidName(url[prefix.Length..]) ? url[prefix.Length..] : null;
    }

    public static string? ContentType(string name) => Path.GetExtension(name) switch
    {
        ".png" => "image/png",
        ".jpg" => "image/jpeg",
        ".webp" => "image/webp",
        _ => null,
    };

    /// <summary>The file type from its magic bytes (PNG, JPEG, WebP); SVG and anything else are refused.</summary>
    public static string? ExtensionOf(ReadOnlySpan<byte> bytes)
    {
        if (bytes.StartsWith((byte[])[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "png";
        if (bytes.StartsWith((byte[])[0xFF, 0xD8, 0xFF])) return "jpg";
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes[8..12].SequenceEqual("WEBP"u8)) return "webp";
        return null;
    }
}
