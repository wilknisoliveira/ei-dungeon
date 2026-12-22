using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Email;
using ei_back.Core.Domain.Entity;
using Microsoft.Extensions.Options;

namespace ei_back.Core.Application.Service.Sparks;

public sealed class PremiumCoverageService(ISparkRepository repository, SparkAllocationService allocation,
    IUnitOfWork unitOfWork, ISparkCreditsClient credits, TimeProvider clock, IOptions<SparkOptions> options,
    SparkNotifications notifications, IOptions<AdministrativeNotificationOptions> recipients)
{
    public async Task MonitorAsync(CancellationToken token)
    {
        var settings = await allocation.GetSettingsAsync(token);
        var now = clock.GetUtcNow();
        var interval = options.Value.QueueIntervalMinutes;
        var cycle = await repository.CurrentCycleAsync(token);
        var queueDue = cycle?.CanAllocate(now) == true &&
            (cycle.LastQueueRunAt is null || Minutes(now) - Minutes(cycle.LastQueueRunAt.Value) >= interval);
        var due = settings.CoverageCheckedAt is not { } last || Minutes(now) - Minutes(last) >= interval || queueDue;
        var paid = await repository.HasPaidObligationsAsync(now, token);
        if (!paid && settings.CoverageCheckedAt is null && !settings.Deficit &&
            settings.LastAlert is null or "Normal") return;
        await EvaluateAsync(token, refresh: due && paid, scheduled: true);
    }

    private static long Minutes(DateTimeOffset time) => time.UtcTicks / TimeSpan.TicksPerMinute;

    public async Task<PremiumCoverage> EvaluateAsync(CancellationToken token, bool refresh = false,
        bool scheduled = false, int? demand = null, int? margin = null)
    {
        if (!scheduled) await allocation.GetSettingsAsync(token);
        var started = clock.GetUtcNow();
        var usage = refresh ? await repository.ConsumptionAsync(token) : 0;
        var dollars = refresh ? await credits.GetBalanceAsync(token) : null;
        var interval = options.Value.QueueIntervalMinutes;
        var (report, previous, sentAt) = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await repository.AcquireLockAsync(ct);
            var settings = await repository.GetSettingsAsync(ct) ?? throw new InvalidOperationException();
            if (demand.HasValue && margin.HasValue)
            {
                settings.Demand = demand.Value;
                settings.Margin = margin.Value;
            }
            var fresh = refresh && (settings.ObservedAt is null || started >= settings.ObservedAt);
            if (fresh)
            {
                settings.RefreshFailed = dollars is null;
                if (dollars is not null)
                {
                    settings.ProviderUsd = dollars;
                    settings.ObservedAt = started;
                    settings.UsageAtObservation = usage;
                }
                if (scheduled) settings.CoverageCheckedAt = started;
            }
            var result = await PremiumCoverage.ReadAsync(repository, settings, clock.GetUtcNow(), interval, ct,
                fresh && dollars.HasValue);
            if (result.Active == 0 && result.Unused == 0) settings.CoverageCheckedAt = null;
            return (result, settings.LastAlert, settings.AlertSentAt);
        }, token);

        var now = clock.GetUtcNow();
        var destinations = recipients.Value.AdministrativeRecipients;
        if (destinations.Length == 0 || report.State == "Normal" && previous is null ||
            previous == report.State && (!report.Blocked || sentAt > now.AddDays(-1))) return report;
        var key = $"premium-coverage/{report.State}/{sentAt?.UtcTicks ?? 0}";
        var body = FormattableString.Invariant($"""
            OpenRouter Premium coverage at {now:u}: {report.State}
            Active subscriptions: {report.Active}. Unused: {report.Unused}. Required: {report.Required}. Target: {report.Target}.
            Last reading: {report.ObservedAt:u}. Available: {report.Available}. Shortfall: {(report.Available is long a ? Math.Max(0, report.Required - a) : (long?)null)}.
            Purchase USD {report.MinimumUsd:0.00} for minimum coverage or USD {report.PreventiveUsd:0.00} for the preventive target when known.
            New free awards blocked by Premium: {report.Blocked}. Independent Free restrictions still apply.
            """);
        if (await notifications.SendCoverageAsync(destinations, report.State, body, key, token))
            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await repository.AcquireLockAsync(ct);
                var settings = await repository.GetSettingsAsync(ct) ?? throw new InvalidOperationException();
                if (settings.AlertSentAt != sentAt) return false;
                settings.LastAlert = report.State;
                settings.AlertSentAt = now;
                return true;
            }, token);
        return report;
    }
}