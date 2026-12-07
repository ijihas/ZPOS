// Which application a business type enables at onboarding; null means "Coming soon" (spec 4.1).
namespace PosSaas.Tenancy.Domain;

public static class BusinessTypes
{
    public static string? ModuleKeyFor(BusinessType type) => type switch
    {
        BusinessType.Laundry => "laundry",
        _ => null,
    };

    public static bool IsAvailable(BusinessType type) => ModuleKeyFor(type) is not null;
}
