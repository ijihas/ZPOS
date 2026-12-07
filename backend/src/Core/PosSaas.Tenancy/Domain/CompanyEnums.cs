// Value types describing a company: business type, lifecycle status, subscription plan, languages.
namespace PosSaas.Tenancy.Domain;

public enum BusinessType
{
    Retail,
    RetailAndDistribution,
    Restaurant,
    Laundry,
    Gym,
    Other,
}

public enum CompanyStatus
{
    Active,
    Suspended,
}

/// <summary>Ordered from lowest to highest; module MinimumPlan comparisons rely on this order.</summary>
public enum SubscriptionPlan
{
    Free,
    Basic,
    Pro,
    Enterprise,
}

public static class Languages
{
    public const string English = "en";
    public const string Arabic = "ar";

    public static readonly IReadOnlyList<string> Supported = [English, Arabic];
}
