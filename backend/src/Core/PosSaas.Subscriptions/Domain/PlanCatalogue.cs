// Seeded plans. Limits and prices are placeholders until pricing is decided (DECISIONS D-011).
namespace PosSaas.Subscriptions.Domain;

public static class PlanCatalogue
{
    public const string Trial = "trial";
    public const string Starter = "starter";
    public const string Professional = "professional";

    public const int TrialDays = 14;

    // Inventory & Accounts is always on (spec 5.12); it is listed so plan screens show it as included.
    private static readonly string[] BasicApps = ["inventory-accounts", "laundry"];
    private static readonly string[] AllApps = ["inventory-accounts", "laundry", "retail-pos", "restaurant", "waiter", "gym", "van-sales", "crm"];

    public static readonly Guid TrialId = new("0193f0a0-0000-7000-8000-000000000001");
    public static readonly Guid StarterId = new("0193f0a0-0000-7000-8000-000000000002");
    public static readonly Guid ProfessionalId = new("0193f0a0-0000-7000-8000-000000000003");

    private static readonly DateTime Seeded = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    public static IReadOnlyList<Plan> Plans { get; } =
    [
        new() { Id = TrialId, Key = Trial, Name = "Trial", MaxBranches = 2, MaxUsers = 5, AllowedModuleKeys = BasicApps, SortOrder = 1, CreatedAt = Seeded },
        new() { Id = StarterId, Key = Starter, Name = "Starter", MaxBranches = 1, MaxUsers = 5, AllowedModuleKeys = BasicApps, SortOrder = 2, CreatedAt = Seeded },
        new() { Id = ProfessionalId, Key = Professional, Name = "Professional", MaxBranches = 5, MaxUsers = 25, AllowedModuleKeys = AllApps, SortOrder = 3, CreatedAt = Seeded },
    ];

    public static IReadOnlyList<PlanPrice> Prices { get; } =
    [
        .. PricesFor(StarterId, 10, ("INR", 999m), ("AED", 59m), ("SAR", 59m), ("QAR", 59m), ("OMR", 6m), ("KWD", 5m), ("BHD", 6m)),
        .. PricesFor(ProfessionalId, 20, ("INR", 2499m), ("AED", 149m), ("SAR", 149m), ("QAR", 149m), ("OMR", 15m), ("KWD", 12m), ("BHD", 15m)),
    ];

    private static IEnumerable<PlanPrice> PricesFor(Guid planId, int idBase, params (string Currency, decimal Price)[] prices) =>
        prices.Select((p, i) => new PlanPrice
        {
            Id = new Guid($"0193f0a0-0000-7000-8000-{idBase + i:000000000000}"),
            PlanId = planId,
            Currency = p.Currency,
            MonthlyPrice = p.Price,
            CreatedAt = Seeded,
        });

    /// <summary>Whole days left before <paramref name="endsAt"/> (0 once passed); null without an end date.</summary>
    public static int? DaysLeft(DateTime? endsAt, DateTime now) =>
        endsAt is { } end ? Math.Max(0, (int)Math.Ceiling((end - now).TotalDays)) : null;
}
