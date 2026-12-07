// Optional company industry (spec 4.1 step 5): a fixed list so reports can group companies; not tied to any app.
namespace PosSaas.Tenancy.Domain;

public static class Industries
{
    public static readonly IReadOnlyList<string> All =
    [
        "laundry", "supermarket", "grocery", "restaurant", "cafe", "retail", "fashion", "electronics", "pharmacy",
        "hardware", "gym", "distribution", "services", "other",
    ];

    public static bool IsKnown(string? value) => value is not null && All.Contains(value);
}
