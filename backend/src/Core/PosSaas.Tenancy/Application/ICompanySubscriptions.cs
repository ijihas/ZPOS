// Port implemented by Subscriptions: plan limits, subscription summaries and the trial for new companies (spec 4.6).
namespace PosSaas.Tenancy.Application;

public sealed record PlanLimits(string PlanKey, int MaxBranches, int MaxUsers, IReadOnlyCollection<string> AllowedModuleKeys);

public sealed record SubscriptionSummary(
    string PlanKey,
    string PlanName,
    string Status,
    DateTime StartsAt,
    DateTime? EndsAt,
    int? DaysLeft);

public interface ICompanySubscriptions
{
    /// <summary>Stages a Trial subscription (14 days) for a company being created.</summary>
    void StageTrial(Guid companyId);

    /// <summary>Limits of the company's current plan; null when the company has no subscription.</summary>
    Task<PlanLimits?> GetLimitsAsync(Guid companyId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, SubscriptionSummary>> GetSummariesAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken cancellationToken = default);
}
