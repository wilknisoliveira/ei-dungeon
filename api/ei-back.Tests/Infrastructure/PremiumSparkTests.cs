using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Email;
using ei_back.Core.Application.Service.Email.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;

namespace ei_back.Tests.Infrastructure;

public class PremiumSparkTests
{
    private readonly DateTimeOffset _now = new(2026, 1, 31, 10, 0, 0, TimeSpan.Zero);
    private readonly SparkSettings _settings = new(1000, 20, 5, 0.0061m, 1, 3);

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static void Transactions<T>(IUnitOfWork unit) =>
        A.CallTo(() => unit.ExecuteInTransactionAsync(A<Func<CancellationToken, Task<T>>>._, A<CancellationToken>._))
            .ReturnsLazily((Func<CancellationToken, Task<T>> action, CancellationToken ct) => action(ct));

    [Fact]
    public async Task Coverage_AlertsOnceAndManualRefreshDoesNotMoveSchedule()
    {
        var clock = new Clock(_now);
        var repo = A.Fake<ISparkRepository>();
        var unit = A.Fake<IUnitOfWork>();
        Transactions<SparkSettings>(unit);
        Transactions<(PremiumCoverage, string?, DateTimeOffset?)>(unit);
        Transactions<bool>(unit);
        var options = Options.Create(new SparkOptions());
        var credits = A.Fake<ISparkCreditsClient>();
        var email = A.Fake<IEmailSender>();
        var paid = SparkGrant.Paid(Guid.NewGuid(), _now, _now.AddMonths(1));
        A.CallTo(() => repo.GetSettingsAsync(default)).Returns(_settings);
        A.CallTo(() => repo.HasPaidObligationsAsync(A<DateTimeOffset>._, default)).Returns(true);
        A.CallTo(() => repo.CommitmentsAsync(A<DateTimeOffset>._, default)).Returns(new List<SparkGrant> { paid });
        A.CallTo(() => credits.GetBalanceAsync(default)).Returns(1m);
        var service = new PremiumCoverageService(repo, new SparkAllocationService(repo, unit, clock, options),
            unit, credits, clock, options, new SparkNotifications(repo, A.Fake<IUserRepository>(), unit, email,
                clock, NullLogger<SparkNotifications>.Instance), Options.Create(new AdministrativeNotificationOptions
                { AdministrativeRecipients = ["operator@example.invalid"] }));
        await service.MonitorAsync(default);
        await service.MonitorAsync(default);
        A.CallTo(() => email.SendAsync(A<OutgoingEmail>._, default)).MustHaveHappenedOnceExactly();
        _settings.Deficit.Should().BeTrue();
        clock.Now = _now.AddMinutes(5);
        A.CallTo(() => credits.GetBalanceAsync(default)).Returns(10m);
        (await service.EvaluateAsync(default, refresh: true)).Blocked.Should().BeFalse();
        _settings.CoverageCheckedAt.Should().Be(_now);
        _settings.ObservedAt.Should().Be(clock.Now);
        clock.Now = _now.AddHours(1);
        await service.MonitorAsync(default);
        _settings.CoverageCheckedAt.Should().Be(clock.Now);
        A.CallTo(() => email.SendAsync(A<OutgoingEmail>._, default)).MustHaveHappenedTwiceExactly();
        A.CallTo(() => repo.WaitingAsync(default)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Request_WhenAwardWouldCauseShortfall_OffersQueueInstead()
    {
        var repo = A.Fake<ISparkRepository>();
        var unit = A.Fake<IUnitOfWork>();
        Transactions<SparkStatus>(unit);
        var cycle = new SparkCycle(_now, _now.AddMonths(1), 1000);
        cycle.SetState(SparkCycleState.Open);
        var paid = SparkGrant.Paid(Guid.NewGuid(), _now, _now.AddMonths(1));
        var player = Guid.NewGuid();
        _settings.ProviderUsd = 570m * _settings.EstimatedUnitCost;
        _settings.ObservedAt = _now;
        A.CallTo(() => repo.GetSettingsAsync(default)).Returns(_settings);
        A.CallTo(() => repo.CurrentCycleAsync(default)).Returns(cycle);
        A.CallTo(() => repo.AvailableAsync(cycle.Id, _now, default)).Returns(1000);
        A.CallTo(() => repo.UserExistsAsync(player, default)).Returns(true);
        A.CallTo(() => repo.CommitmentsAsync(_now, default)).Returns(new List<SparkGrant> { paid });
        var service = new SparkAllocationService(repo, unit, new Clock(_now), Options.Create(new SparkOptions()));
        (await service.RequestAsync(player, default)).QueueState.Should().Be(SparkQueueState.Offered);
        A.CallTo(() => repo.AddGrant(A<SparkGrant>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Queue_MixedRequests_AwardsSubscribersThenInitialThenRefills()
    {
        var repo = A.Fake<ISparkRepository>();
        var unit = A.Fake<IUnitOfWork>();
        Transactions<bool>(unit);
        var cycle = new SparkCycle(_now.AddDays(-15), _now.AddDays(15), 1000);
        cycle.SetState(SparkCycleState.Open);
        var queue = Enumerable.Range(0, 6).Select(i => new SparkQueueRequest(Guid.NewGuid(),
            i == 2 ? SparkGrantKind.Initial : SparkGrantKind.Refill, _now.AddDays(-7 + i), "en")).ToList();
        for (var i = 0; i < queue.Count; i++) queue[i].Accept(queue[i].OfferedAt, i);
        var paid = queue.Skip(3).Select(r => SparkGrant.Paid(r.UserId, _now.AddDays(-10), _now.AddDays(20))).ToList();
        foreach (var grant in paid)
            typeof(SparkGrant).GetProperty(nameof(SparkGrant.Consumed))!.SetValue(grant, 750);
        _settings.ObservedAt = _now;
        _settings.ProviderUsd = 10m;
        A.CallTo(() => repo.CurrentCycleAsync(default)).Returns(cycle);
        A.CallTo(() => repo.AvailableAsync(cycle.Id, _now, default)).Returns(1000);
        A.CallTo(() => repo.CommitmentsAsync(_now, default)).Returns(paid);
        A.CallTo(() => repo.WaitingAsync(default)).Returns(queue.AsEnumerable().Reverse().ToList());
        A.CallTo(() => repo.FreeRecipientsAsync(A<Guid[]>._, default)).Returns(queue.Take(2).Select(r => r.UserId).ToList());
        A.CallTo(() => repo.QueueGrantsAsync(A<Guid[]>._, _now, default)).Returns(paid);
        var grants = new List<SparkGrant>();
        A.CallTo(() => repo.AddGrant(A<SparkGrant>._)).Invokes((SparkGrant g) => grants.Add(g));
        var service = new SparkAllocationService(repo, unit, new Clock(_now), Options.Create(new SparkOptions()));
        await service.ProcessQueueAsync(cycle, _settings, _now, default);
        grants.Select(g => g.UserId).Should().Equal(new[] { 3, 4, 5, 2, 0, 1 }.Select(i => queue[i].UserId));
        grants.Select(g => g.Amount).Should().Equal(5, 5, 5, 20, 5, 5);
        grants.Should().OnlyContain(g => g.ExpiresAt == _now.AddHours(24));
    }

    [Theory]
    [InlineData(41249, "Deficit")]
    [InlineData(41250, "Warning")]
    [InlineData(49499, "Warning")]
    [InlineData(49500, "Normal")]
    public void Coverage_UsesRemainingObligationsAndThresholds(int available, string state)
    {
        var grants = Enumerable.Range(0, 100).Select(_ => SparkGrant.Paid(Guid.NewGuid(), _now, _now.AddMonths(1))).ToList();
        _settings.ObservedAt = _now;
        _settings.ProviderUsd = available * _settings.EstimatedUnitCost;
        var full = PremiumCoverage.Calculate(grants, _settings, _now, 60, 0, true);
        full.Required.Should().Be(56250);
        full.Target.Should().Be(67500);
        foreach (var grant in grants)
            typeof(SparkGrant).GetProperty(nameof(SparkGrant.Consumed))!.SetValue(grant, 200);

        var result = PremiumCoverage.Calculate(grants, _settings, _now, 60, 0, true);
        result.Required.Should().Be(41250);
        result.Target.Should().Be(49500);
        result.State.Should().Be(state);
        result.Projected.Should().Be(56250);
        result.Allows(1).Should().Be(available > 41250);
        if (available == 41249) result.MinimumUsd.Should().Be(0.01m);
    }

    [Fact]
    public void Coverage_FailedRefreshBlocksOnlyAfterTwoIntervals()
    {
        var grant = SparkGrant.Paid(Guid.NewGuid(), _now, _now.AddMonths(1));
        var free = new SparkGrant(grant.UserId, Guid.NewGuid(), SparkGrantKind.Initial, 20, _now);
        _settings.RefreshFailed = true;
        _settings.ProviderUsd = 1000 * _settings.EstimatedUnitCost;
        _settings.ObservedAt = _now;
        var early = PremiumCoverage.Calculate([grant, free], _settings, _now.AddHours(1), 60, 3);
        early.Available.Should().Be(977);
        early.Blocked.Should().BeFalse();
        PremiumCoverage.Calculate([grant], _settings, _now.AddHours(2), 60, 3).State.Should().Be("Unknown");
        PremiumCoverage.Calculate([free], _settings, _now.AddHours(2), 60, 3).Blocked.Should().BeFalse();
    }

    [Fact]
    public void Ordering_EarliestExpiryWithFreeTieBreakAndIndependentLease()
    {
        var user = Guid.NewGuid();
        var paid = SparkGrant.Paid(user, _now, _now.AddDays(1));
        var free = new SparkGrant(user, Guid.NewGuid(), SparkGrantKind.Initial, 20, _now);
        var refill = new SparkGrant(user, Guid.NewGuid(), SparkGrantKind.Refill, 5, _now.AddHours(1));
        var now = _now.AddHours(2);
        SparkAllocationService.Ordered([paid, free, refill], now).Should().Equal(free, paid, refill);
        var id = Guid.NewGuid();
        paid.Reserve(id, Guid.NewGuid(), default, null, paid.ExpiresAt.AddMinutes(1), now);
        paid.Spendable(paid.ExpiresAt).Should().Be(0);
        paid.HasReservation(paid.ExpiresAt).Should().BeTrue();
        paid.Confirm(Guid.NewGuid());
        paid.FindReceipt(id).Should().NotBeNull();
        paid.Consumed.Should().Be(1);
        free.Consumed.Should().Be(0);
    }

    [Fact]
    public void Queue_PriorityDoesNotAgeAndPurchaseClosesWithoutFulfillment()
    {
        var requests = Enumerable.Range(0, 6).Select(i => new SparkQueueRequest(Guid.NewGuid(),
            i == 2 ? SparkGrantKind.Initial : SparkGrantKind.Refill, _now.AddDays(i), "en")).ToList();
        for (int i = 0; i < requests.Count; i++) requests[i].Accept(requests[i].OfferedAt, i);
        requests.AsEnumerable().Reverse().OrderBy(r => SparkAllocationService.Priority(r.EntryOrder >= 3, r.Kind))
            .ThenBy(r => r.EntryOrder).Select(r => r.EntryOrder).Should().Equal(3L, 4L, 5L, 2L, 0L, 1L);
        requests[0].Close(_now.AddDays(7));
        requests[0].State.Should().Be(SparkQueueState.Closed);
        requests[0].NoticeSentAt.Should().BeNull();
    }
}