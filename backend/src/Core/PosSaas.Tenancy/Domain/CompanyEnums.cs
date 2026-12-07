// Value types describing a company: business type, lifecycle status, tax mode, languages.
namespace PosSaas.Tenancy.Domain;

/// <summary>Spec 4.1. Only Laundry can be chosen in the MVP; the others are shown as "Coming soon".</summary>
public enum BusinessType
{
    Laundry,
    Supermarket,
    Restaurant,
    Gym,
    VanSales,
}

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
