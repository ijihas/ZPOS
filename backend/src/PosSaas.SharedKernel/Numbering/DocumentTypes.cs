// Document types a module numbers (spec 5.3): key and default prefix. Modules register them like permissions; the
// numbering service (Tenancy) merges them into the catalogue and issues per-branch, per-year numbers.
using Microsoft.Extensions.DependencyInjection;

namespace PosSaas.SharedKernel.Numbering;

/// <param name="Key">"area.document", e.g. "laundry.order"; the UI translates it (numbering.types.&lt;key&gt;).</param>
/// <param name="DefaultPrefix">Prefix until the company changes it, e.g. "LD" → LD-BR1-2627-000123.</param>
/// <param name="IncludeBranchCode">Default for the branch part (master codes such as PRD-000001 leave it out).</param>
/// <param name="IncludeFinancialYear">Default for the year part.</param>
public sealed record DocumentTypeDefinition(string Key, string DefaultPrefix, bool IncludeBranchCode = true, bool IncludeFinancialYear = true);

/// <summary>Registered by each module; the numbering service merges all sources.</summary>
public sealed record DocumentTypeSource(IReadOnlyList<DocumentTypeDefinition> Types);

public static class DocumentTypeServiceCollectionExtensions
{
    public static IServiceCollection AddDocumentTypes(this IServiceCollection services, params DocumentTypeDefinition[] types) =>
        services.AddSingleton(new DocumentTypeSource(types));
}

/// <summary>Issues the next document number for a branch (concurrency-safe; numbers are never reused).</summary>
public interface IDocumentNumbers
{
    /// <summary>
    /// The next number for <paramref name="documentType"/> at <paramref name="branchId"/>, in the financial year of
    /// <paramref name="date"/> (UTC; converted to the company's time zone), e.g. "LD-BR1-2627-000123".
    /// </summary>
    Task<string> NextAsync(Guid branchId, string documentType, DateTime date, CancellationToken ct = default);
}
