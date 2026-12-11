// Plans and subscriptions: implements the Tenancy port (limits, summaries, trial) and the admin/company use cases.
using Microsoft.EntityFrameworkCore;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.Subscriptions.Domain;
using PosSaas.Tenancy.Application;
using PosSaas.Tenancy.Domain;

namespace PosSaas.Subscriptions.Application;

public sealed record PlanResponse(
    string Key, string Name, int MaxBranches, int MaxUsers, string[] AllowedModuleKeys, IReadOnlyDictionary<string, decimal> MonthlyPrices);

public sealed record AssignPlanRequest(string PlanKey, SubscriptionStatus Status, DateTime? StartsAt = null, DateTime? EndsAt = null);

public sealed record SubscriptionUsage(int Branches, int ActiveUsers);

public sealed record CompanySubscriptionResponse(SubscriptionSummary Subscription, PlanResponse Plan, SubscriptionUsage Usage);

public sealed class SubscriptionService(
    AppDbContext db,
    ITenantContext context,
    ICompanyMembershipDirectory memberships,
    IAuditLog audit,
    TimeProvider clock) : ICompanySubscriptions
{
    public static readonly Error PlanNotFound = Error.NotFound("plan.not_found", "Plan not found.");
    public static readonly Error CompanyNotFound = Error.NotFound("company.not_found", "Company not found.");
    public static readonly Error NoSubscription = Error.NotFound("subscription.not_found", "The company has no subscription.");

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public void StageTrial(Guid companyId) => db.Add(new CompanySubscription
    {
        TenantId = companyId,
        PlanId = PlanCatalogue.TrialId,
        Status = SubscriptionStatus.Trial,
        StartsAt = Now,
        EndsAt = Now.AddDays(PlanCatalogue.TrialDays),
    });

    public async Task<PlanLimits?> GetLimitsAsync(Guid companyId, CancellationToken ct = default) =>
        await (from s in Subscriptions()
               join p in db.Set<Plan>() on s.PlanId equals p.Id
               where s.TenantId == companyId
               select new PlanLimits(p.Key, p.MaxBranches, p.MaxUsers, p.AllowedModuleKeys)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, SubscriptionSummary>> GetSummariesAsync(IReadOnlyCollection<Guid> companyIds, CancellationToken ct = default)
    {
        var rows = await (from s in Subscriptions()
                          join p in db.Set<Plan>() on s.PlanId equals p.Id
                          where companyIds.Contains(s.TenantId)
                          select new { s.TenantId, p.Key, p.Name, s.Status, s.StartsAt, s.EndsAt }).ToListAsync(ct);
        return rows.ToDictionary(r => r.TenantId, r => new SubscriptionSummary(
            r.Key, r.Name, r.Status.ToString(), r.StartsAt, r.EndsAt, PlanCatalogue.DaysLeft(r.EndsAt, Now)));
    }

    public async Task<List<PlanResponse>> ListPlansAsync(CancellationToken ct)
    {
        var plans = await db.Set<Plan>().Where(p => p.IsActive).OrderBy(p => p.SortOrder).ToListAsync(ct);
        var prices = await db.Set<PlanPrice>().ToListAsync(ct);
        return plans.Select(p => ToResponse(p, prices)).ToList();
    }

    /// <summary>Settings → Subscription (read-only): current plan, days left, limits and usage.</summary>
    public async Task<Result<CompanySubscriptionResponse>> GetCurrentAsync(CancellationToken ct)
    {
        var companyId = context.TenantId;
        var subscription = await Subscriptions().FirstOrDefaultAsync(s => s.TenantId == companyId, ct);
        if (subscription is null) return NoSubscription;

        var plan = await db.Set<Plan>().FirstAsync(p => p.Id == subscription.PlanId, ct);
        var prices = await db.Set<PlanPrice>().Where(p => p.PlanId == plan.Id).ToListAsync(ct);
        var branches = await db.Set<Branch>().CountAsync(ct);
        var users = (await memberships.CountActiveUsersAsync([companyId], ct)).GetValueOrDefault(companyId);

        return new CompanySubscriptionResponse(
            (await GetSummariesAsync([companyId], ct))[companyId], ToResponse(plan, prices), new SubscriptionUsage(branches, users));
    }

    /// <summary>Platform admin: assign a plan and dates manually (spec 4.6: no online payments in the MVP).</summary>
    public async Task<Result<SubscriptionSummary>> AssignAsync(Guid companyId, AssignPlanRequest request, CancellationToken ct)
    {
        var invalid = new ValidationErrors()
            .AddIf(string.IsNullOrWhiteSpace(request.PlanKey), "planKey", "validation.required")
            .AddIf(!Enum.IsDefined(request.Status), "status", "validation.invalid_value")
            .AddIf(request.EndsAt is { } end && end <= (request.StartsAt ?? Now), "endsAt", "validation.invalid_value")
            .ToError();
        if (invalid is not null) return invalid;

        if (!await db.Set<Company>().AnyAsync(c => c.Id == companyId, ct)) return CompanyNotFound;
        var plan = await db.Set<Plan>().FirstOrDefaultAsync(p => p.Key == request.PlanKey.Trim().ToLower(), ct);
        if (plan is null) return PlanNotFound;

        var subscription = await Subscriptions().FirstOrDefaultAsync(s => s.TenantId == companyId, ct);
        var previous = subscription is null ? null : new { subscription.PlanId, subscription.Status, subscription.StartsAt, subscription.EndsAt };
        if (subscription is null)
        {
            subscription = new CompanySubscription { TenantId = companyId };
            db.Add(subscription);
        }
        subscription.PlanId = plan.Id;
        subscription.Status = request.Status;
        subscription.StartsAt = request.StartsAt?.ToUniversalTime() ?? Now;
        subscription.EndsAt = request.EndsAt?.ToUniversalTime();

        audit.Record(AuditActions.PlanChanged, nameof(CompanySubscription), subscription.Id,
            new { previous, plan = plan.Key, request.Status, subscription.StartsAt, subscription.EndsAt }, companyId);
        await db.SaveChangesAsync(ct);
        return (await GetSummariesAsync([companyId], ct))[companyId];
    }

    /// <summary>Subscriptions across companies (the admin and onboarding paths run outside the company filter).</summary>
    private IQueryable<CompanySubscription> Subscriptions() => db.Set<CompanySubscription>().IgnoreQueryFilters().Where(s => !s.IsDeleted);

    private static PlanResponse ToResponse(Plan p, IEnumerable<PlanPrice> prices) => new(
        p.Key, p.Name, p.MaxBranches, p.MaxUsers, p.AllowedModuleKeys,
        prices.Where(x => x.PlanId == p.Id).OrderBy(x => x.Currency).ToDictionary(x => x.Currency, x => x.MonthlyPrice));
}
