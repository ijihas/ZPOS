// A subscription plan (global, seeded): limits and allowed applications, with a monthly price per currency.
using PosSaas.SharedKernel;

namespace PosSaas.Subscriptions.Domain;

public sealed class Plan : Entity
{
    /// <summary>Stable key: "trial", "starter", "professional".</summary>
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public int MaxBranches { get; set; }
    public int MaxUsers { get; set; }
    public string[] AllowedModuleKeys { get; set; } = [];
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

public sealed class PlanPrice : Entity
{
    public Guid PlanId { get; set; }

    /// <summary>ISO 4217.</summary>
    public string Currency { get; set; } = string.Empty;

    public decimal MonthlyPrice { get; set; }
}
