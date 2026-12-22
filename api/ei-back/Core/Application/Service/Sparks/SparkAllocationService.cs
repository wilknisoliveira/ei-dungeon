using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ei_back.Core.Application.Service.Sparks;

public sealed record SparkStatus(Guid? GrantId, int Balance, DateTimeOffset? ExpiresAt, bool CanRequest,
    Guid? QueueRequestId, SparkQueueState? QueueState, SparkGrantKind? QueueKind, SparkCycleState? CycleState,
    DateTimeOffset ServerTime)
{
    public List<SparkLot> Lots { get; init; } = [];
    public bool Premium { get; init; }
    public bool QueueClosed { get; init; }
}

public sealed record SparkLot(Guid Id, string Kind, int Balance, DateTimeOffset ExpiresAt, int Reserved);

public sealed class SparkAllocationService(ISparkRepository repository, IUnitOfWork unitOfWork, TimeProvider clock,
    IOptions<SparkOptions> options)
{
    public Task<SparkSettings> GetSettingsAsync(CancellationToken cancellationToken) =>
        UnderLockAsync(now => LoadSettingsAsync(cancellationToken), cancellationToken);

    public Task<SparkStatus> StatusAsync(Guid userId, CancellationToken cancellationToken) =>
        UnderLockAsync(async now => ToStatus(await InspectAsync(userId, now, cancellationToken), now),
            cancellationToken);

    public Task<SparkStatus> RequestAsync(Guid userId, CancellationToken cancellationToken, string cultureName = "en") =>
        UnderLockAsync(async now =>
        {
            var account = await InspectAsync(userId, now, cancellationToken);
            if (account.Queue is not null || !account.Eligible || !await repository.UserExistsAsync(userId, cancellationToken))
                return ToStatus(account, now);

            var settings = await LoadSettingsAsync(cancellationToken);
            var amount = 0;
            if (account.Cycle is { } cycle && cycle.CanAllocate(now)
                && (await repository.WaitingAsync(cancellationToken)).Count == 0)
            {
                var available = await repository.AvailableAsync(cycle.Id, now, cancellationToken);
                amount = GrantAmount(account.Kind, settings, available, cycle.ControlLine(now));
            }

            if (amount > 0 && !(await CoverageAsync(settings, now, cancellationToken)).Allows(amount))
                amount = 0;
            if (amount > 0)
            {
                var grant = new SparkGrant(userId, account.Cycle!.Id, account.Kind, amount, now) { SubscriberRefill = account.Premium };
                repository.AddGrant(grant);
                account = account with { Grants = [grant], Eligible = false, Kind = SparkGrantKind.Refill };
            }
            else
            {
                var request = new SparkQueueRequest(userId, account.Kind, now, PlayerCulture(cultureName));
                repository.AddRequest(request);
                account = account with { Queue = request };
            }

            return ToStatus(account, now);
        }, cancellationToken);

    public Task<SparkStatus> DecideAsync(Guid userId, Guid requestId, bool accept,
        CancellationToken cancellationToken) =>
        UnderLockAsync(async now =>
        {
            var account = await InspectAsync(userId, now, cancellationToken);
            if (account.Queue is not { State: SparkQueueState.Offered } request || request.Id != requestId
                || !await repository.UserExistsAsync(userId, cancellationToken))
                return ToStatus(account, now);

            if (accept)
            {
                if (account.Eligible)
                    request.Accept(now, await repository.NextQueueOrderAsync(cancellationToken));
            }
            else
            {
                request.Decline(now);
                account = account with { Queue = null };
            }

            return ToStatus(account, now);
        }, cancellationToken);

    public Task ProcessQueueAsync(CancellationToken cancellationToken) =>
        UnderLockAsync(async now =>
        {
            var cycle = await repository.CurrentCycleAsync(cancellationToken);
            if (cycle is not null)
                await ProcessQueueAsync(cycle, await LoadSettingsAsync(cancellationToken), now, cancellationToken);
            return true;
        }, cancellationToken);

    // The coordinator may process a newly opened cycle inside its own Spark transaction.
    public async Task ProcessQueueAsync(SparkCycle cycle, SparkSettings settings, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var minute = now.UtcTicks / TimeSpan.TicksPerMinute;
        if (!cycle.CanAllocate(now) || (cycle.LastQueueRunAt is { } previous
            && minute - previous.UtcTicks / TimeSpan.TicksPerMinute < options.Value.QueueIntervalMinutes))
            return;

        var available = await repository.AvailableAsync(cycle.Id, now, cancellationToken);
        var controlLine = cycle.ControlLine(now);
        var candidates = new List<(SparkQueueRequest Request, AccountAvailability Account)>();
        var queue = await repository.WaitingAsync(cancellationToken);
        var users = queue.Select(r => r.UserId).ToArray();
        var current = (await repository.QueueGrantsAsync(users, now, cancellationToken)).ToLookup(g => g.UserId);
        var recipients = (await repository.FreeRecipientsAsync(users, cancellationToken)).ToHashSet();
        foreach (var waiting in queue)
        {
            var account = Availability(current[waiting.UserId], recipients.Contains(waiting.UserId), cycle,
                waiting, now);
            if (account.Grants.Any(g => g.Spendable(now) > 0))
                waiting.Close(now);
            else if (account.Eligible)
                candidates.Add((waiting, account));
        }

        var coverage = await CoverageAsync(settings, now, cancellationToken);
        long awarded = 0;
        foreach (var (request, account) in candidates
            .OrderBy(item => Priority(item.Account.Premium, item.Account.Kind))
            .ThenBy(item => item.Request.EntryOrder))
        {
            var amount = GrantAmount(account.Kind, settings, available, controlLine);
            if (amount == 0 || !coverage.Allows(awarded + amount)) break;
            awarded += amount;

            repository.AddGrant(new SparkGrant(request.UserId, cycle.Id, account.Kind, amount, now, request.Id)
                { SubscriberRefill = account.Premium });
            request.Fulfill();
            available -= amount;
        }

        cycle.MarkQueueRun(now);
    }

    public Task<PremiumCoverage> CoverageAsync(SparkSettings settings, DateTimeOffset now, CancellationToken token) =>
        PremiumCoverage.ReadAsync(repository, settings, now, options.Value.QueueIntervalMinutes, token);

    private async Task<SparkSettings> LoadSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await repository.GetSettingsAsync(cancellationToken);
        if (settings is not null) return settings;

        var defaults = options.Value;
        settings = new SparkSettings(defaults.Capacity, defaults.InitialAmount, defaults.RefillAmount,
            defaults.EstimatedUnitCost, defaults.ClosingDay, defaults.RenewalLeadDays);
        repository.AddSettings(settings);
        return settings;
    }

    private async Task<AccountAvailability> InspectAsync(Guid userId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var cycle = await repository.CurrentCycleAsync(cancellationToken);
        var grants = await repository.UserGrantsAsync(userId, cancellationToken);
        var request = await repository.ActiveRequestAsync(userId, cancellationToken);
        var account = Availability(grants, grants.Any(g => g.Kind != SparkGrantKind.Premium), cycle, request, now);
        var closed = request is null && account.Premium && await repository.LastQueueClosedAsync(userId, cancellationToken);
        return account with { Closed = closed };
    }

    private static AccountAvailability Availability(IEnumerable<SparkGrant> grants, bool receivedFree,
        SparkCycle? cycle, SparkQueueRequest? request, DateTimeOffset now)
    {
        var active = Ordered(grants, now).ToList();
        var premium = grants.Any(grant => grant.IsPremiumActive(now));
        var kind = premium || receivedFree ? SparkGrantKind.Refill : SparkGrantKind.Initial;
        return new AccountAvailability(cycle, active, request, kind, active.Count == 0, premium, false);
    }

    private Task<T> UnderLockAsync<T>(Func<DateTimeOffset, Task<T>> operation, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await repository.AcquireLockAsync(ct);
            return await operation(clock.GetUtcNow());
        }, cancellationToken);

    private static int GrantAmount(SparkGrantKind kind, SparkSettings settings, int available, decimal controlLine) =>
        kind == SparkGrantKind.Initial
            ? Math.Clamp(available, 0, settings.InitialAmount)
            : available - (decimal)settings.RefillAmount >= controlLine ? settings.RefillAmount : 0;

    private static SparkStatus ToStatus(AccountAvailability account, DateTimeOffset now)
    {
        var cycleState = account.Cycle?.State;
        if (cycleState == SparkCycleState.Open && account.Cycle is { } cycle && !cycle.CanAllocate(now))
            cycleState = SparkCycleState.Blocked;

        var first = account.Grants.FirstOrDefault(g => g.Spendable(now) > 0);
        return new SparkStatus(first?.Id, account.Grants.Sum(g => g.Spendable(now)), first?.ExpiresAt,
            account.Eligible && account.Queue is null, account.Queue?.Id, account.Queue?.State,
            account.Kind, cycleState, now)
        {
            Premium = account.Premium,
            QueueClosed = account.Closed,
            Lots = account.Grants.Select(g => new SparkLot(g.Id, g.Kind.ToString(), g.Spendable(now),
                g.ExpiresAt, g.HasReservation(now) ? g.Reserved : 0)).ToList()
        };
    }

    private static string PlayerCulture(string cultureName)
    {
        if (cultureName.StartsWith("pt", StringComparison.OrdinalIgnoreCase)) return "pt-BR";
        return cultureName.StartsWith("es", StringComparison.OrdinalIgnoreCase) ? "es" : "en";
    }

    public static IEnumerable<SparkGrant> Ordered(IEnumerable<SparkGrant> grants, DateTimeOffset now) =>
        grants.Where(g => g.Spendable(now) > 0 || g.HasReservation(now))
            .OrderBy(g => g.ExpiresAt).ThenBy(g => g.Kind == SparkGrantKind.Premium)
            .ThenBy(g => g.GrantedAt).ThenBy(g => g.Id);

    public static int Priority(bool premium, SparkGrantKind kind) =>
        premium ? 0 : kind == SparkGrantKind.Initial ? 1 : 2;

    private sealed record AccountAvailability(SparkCycle? Cycle, List<SparkGrant> Grants, SparkQueueRequest? Queue,
        SparkGrantKind Kind, bool Eligible, bool Premium, bool Closed);
}
