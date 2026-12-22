using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.Service.Sparks;

public sealed record PremiumCoverage(int Demand, int Margin, string State, DateTimeOffset? ObservedAt,
    bool RefreshFailed, int Active, long Contracted, long Projected, long Unused, long Required, long Target,
    long? Available, decimal? MinimumUsd, decimal? PreventiveUsd, long FreeByPremium, long FreeByFree,
    int SampleSize, decimal? Utilization, bool Blocked)
{
    public bool Allows(long award) => !Blocked && (Active == 0 && Unused == 0 || Available >= Required + award);

    public static async Task<PremiumCoverage> ReadAsync(ISparkRepository repository, SparkSettings settings,
        DateTimeOffset now, int interval, CancellationToken token, bool confirmed = false)
    {
        var grants = await repository.CommitmentsAsync(now, token);
        var usage = await repository.ConsumptionAsync(token);
        return Calculate(grants, settings, now, interval, usage, confirmed);
    }

    public static PremiumCoverage Calculate(List<SparkGrant> grants, SparkSettings settings, DateTimeOffset now,
        int interval, long usage, bool confirmed = false)
    {
        var factor = settings.Demand / 100m;
        var paid = grants.Where(g => g.Kind == SparkGrantKind.Premium && !g.Blocked && !g.Revoked && g.ExpiresAt > now).ToList();
        var active = paid.Count(g => g.GrantedAt <= now);
        var contracted = 750L * paid.Count(g => g.GrantedAt <= now && !g.Restored);
        var unused = paid.Sum(g => (long)g.Amount - g.Consumed);
        var required = (long)Math.Ceiling(paid.Sum(g => Math.Max(g.HasReservation(now) ? g.Reserved : 0,
            factor * (g.Amount - g.Consumed))));
        var target = (long)Math.Ceiling(required * (1 + settings.Margin / 100m));
        var free = grants.Where(g => g.Kind != SparkGrantKind.Premium).ToList();
        var committed = free.Where(g => g.ExpiresAt > now).Sum(g => (long)g.Amount - g.Consumed)
            + grants.Where(g => g.HasReservation(now) && (g.ExpiresAt <= now || g.Blocked || g.Revoked)).Sum(g => (long)g.Reserved)
            + Math.Max(0, usage - settings.UsageAtObservation);
        var cost = settings.EstimatedUnitCost;
        long? available = settings.ProviderUsd is { } dollars
            ? SparkOperationalPolicy.ToEstimatedSparks(dollars, cost) - committed : null;
        var stale = settings.ObservedAt is null || now >= settings.ObservedAt.Value.AddMinutes(2d * interval);
        if (confirmed || paid.Count == 0 || !stale && available < required)
            settings.Deficit = paid.Count > 0 && available < required;
        var state = paid.Count == 0 ? "Normal" : stale ? "Unknown" :
            settings.Deficit ? "Deficit" : available < target ? "Warning" : "Normal";
        var completed = grants.Where(g => g.Kind == SparkGrantKind.Premium && !g.WasDisputed && !g.Revoked
            && g.ExpiresAt <= now && g.ExpiresAt > now.AddDays(-30)).ToList();
        decimal? TopUp(long goal) => available is { } balance
            ? Math.Ceiling(Math.Max(0m, (decimal)goal - balance) * cost * 100m) / 100m : null;
        long FreeUsage(bool subscribed) => free.Where(g => g.SubscriberRefill == subscribed &&
            g.GrantedAt > now.AddDays(-30)).Sum(g => (long)g.Consumed);
        return new PremiumCoverage(settings.Demand, settings.Margin, state, settings.ObservedAt, settings.RefreshFailed,
            active, contracted, (long)Math.Ceiling(contracted * factor), unused, required, target, available,
            TopUp(required), TopUp(target), FreeUsage(true), FreeUsage(false), completed.Count,
            completed.Count == 0 ? null : completed.Sum(g => (decimal)g.Consumed) * 100 / completed.Sum(g => (decimal)g.Amount),
            state is "Deficit" or "Unknown");
    }
}