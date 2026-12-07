// The company's current subscription (one live row per company). Spec 4.6.
using PosSaas.SharedKernel;

namespace PosSaas.Subscriptions.Domain;

public enum SubscriptionStatus
{
    Trial,
    Active,
    PastDue,
    Cancelled,
}

public sealed class CompanySubscription : BaseEntity
{
    public Guid PlanId { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime? EndsAt { get; set; }
}
