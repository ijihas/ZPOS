// Value types describing a company: lifecycle status, tax mode, languages.
namespace PosSaas.Tenancy.Domain;

public enum CompanyStatus
{
    Active,
    Suspended,
}

/// <summary>Spec 5.2: India GST, GCC VAT, or no tax.</summary>
public enum TaxMode
{
    None,
    IndiaGST,
    GCCVAT,
}

public enum BranchStatus
{
    Active,
    Inactive,
}

public static class Languages
{
    public const string English = "en";
    public const string Arabic = "ar";

    public static readonly IReadOnlyList<string> Supported = [English, Arabic];
}
