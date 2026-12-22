using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.Subscription;
using ei_back.Core.Application.UseCase.Subscription.Dtos;
using ei_back.Core.Domain.Entity;
using ei_back.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ei_back.Tests.Infrastructure;

public sealed class SubscriptionLifecycleTests
{
    private readonly PremiumAccount account = new()
    {
        UserId = Guid.NewGuid(), CustomerId = "cus", SessionId = "cs", State = "Processing", Currency = "USD"
    };
    private readonly List<PremiumPayment> payments = [];
    private readonly DateTimeOffset now = DateTimeOffset.UtcNow;
    private readonly IBillingRepository repository = A.Fake<IBillingRepository>();
    private readonly ISparkRepository sparks = A.Fake<ISparkRepository>();
    private readonly IUnitOfWork unit = A.Fake<IUnitOfWork>();
    private readonly IBillingProvider provider = A.Fake<IBillingProvider>();
    private readonly ISubscriptionNotifications notices = A.Fake<ISubscriptionNotifications>();
    private readonly SubscriptionLifecycleService lifecycle;
    private readonly BillingEvent paid;
    private readonly HashSet<string> receipts = [];

    public SubscriptionLifecycleTests()
    {
        lifecycle = new(repository, sparks, unit, provider, notices,
            NullLogger<SubscriptionLifecycleService>.Instance);
        A.CallTo(() => repository.OwnerAsync(A<string?>._, A<string?>._, default)).Returns(account.UserId);
        A.CallTo(() => repository.AccountAsync(account.UserId, default)).Returns(account);
        A.CallTo(() => repository.PaymentsAsync(account.UserId, default)).Returns(payments);
        A.CallTo(() => repository.Add(A<PremiumPayment>._)).Invokes((PremiumPayment payment) => payments.Add(payment));
        A.CallTo(() => repository.Record(A<string>._)).Invokes((string id) => { receipts.Add(id); });
        A.CallTo(() => repository.ReceivedAsync(A<string>._, default)).ReturnsLazily((string id, CancellationToken _) => receipts.Contains(id));
        A.CallTo(() => unit.ExecuteInTransactionAsync(A<Func<CancellationToken, Task<bool>>>._, default))
            .ReturnsLazily((Func<CancellationToken, Task<bool>> run, CancellationToken ct) => run(ct));
        A.CallTo(() => provider.SessionAsync("cs", false, default)).Returns(new CheckoutSession("cs", "complete", null, "sub"));
        paid = new("evt", "Paid", now, "cus", "sub", Invoice: "in", Intent: "pi", Currency: "USD",
            Start: now, End: now.AddMonths(1));
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("BRL")]
    public async Task Payment_OverlappingEvents_IssuesOnce(string currency)
    {
        account.Currency = currency;
        await lifecycle.ApplyAsync(paid with { Currency = currency }, default);
        await lifecycle.ApplyAsync(paid with { Currency = currency, Id = "again" }, default);
        payments.Should().ContainSingle().Which.Grant.Spendable(now).Should().Be(750);
        payments.Single().Grant.Spendable(now.AddMonths(1)).Should().Be(0);
        payments.Single().IsFirstPurchase.Should().BeTrue();
        account.State.Should().Be("Active");
    }

    [Fact]
    public async Task Recovery_ReorderedFailure_UsesNewPeriodOnce()
    {
        await lifecycle.ApplyAsync(paid, default);
        var failure = new BillingEvent("failed", "Pending", now.AddMonths(1), "cus", "sub");
        await lifecycle.ApplyAsync(failure, default);
        account.State.Should().Be("Pending");
        var recovered = failure.At.AddDays(4);
        await lifecycle.ApplyAsync(paid with { Id = "recovery", At = recovered, Start = recovered,
            End = recovered.AddMonths(1), Invoice = "in2", Intent = "pi2" }, default);
        await lifecycle.ApplyAsync(failure with { Id = "late" }, default);
        account.State.Should().Be("Active");
        payments.Last().Grant.ExpiresAt.Should().Be(recovered.AddMonths(1));
        payments.Last().IsFirstPurchase.Should().BeFalse();
        A.CallTo(() => notices.CancelRemindersAsync(account.UserId, default)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Refund_RepeatedConfirmation_RevokesOnlyOnce()
    {
        await lifecycle.ApplyAsync(paid, default);
        var refund = new BillingEvent("refund", "Refund", now.AddDays(1), "cus", Intent: "pi");
        await lifecycle.ApplyAsync(refund, default);
        await lifecycle.ApplyAsync(refund with { Id = "retry" }, default);
        payments.Single().Grant.Revoked.Should().BeTrue();
        account.State.Should().Be("Ended");
        A.CallTo(() => provider.StopAsync("sub", default)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData("Won", 123)]
    [InlineData("Lost", 0)]
    public async Task Dispute_AfterOriginalExpiry_RestoresOnlyOwedBalance(string result, int expected)
    {
        await lifecycle.ApplyAsync(paid, default);
        var grant = payments.Single().Grant;
        for (var i = 0; i < 627; i++)
        {
            grant.Reserve(Guid.NewGuid(), Guid.NewGuid(), default, null, now.AddMinutes(1), now);
            grant.Confirm(Guid.NewGuid());
        }
        var opening = new BillingEvent("opened", "Dispute", grant.ExpiresAt.AddDays(-3), Intent: "pi", Dispute: "d");
        await lifecycle.ApplyAsync(opening, default);
        grant.Spendable(opening.At).Should().Be(0);
        var resolution = opening with { Id = "close", Kind = result, At = opening.At.AddDays(8) };
        await lifecycle.ApplyAsync(resolution, default);
        await lifecycle.ApplyAsync(resolution, default);
        grant.Spendable(resolution.At).Should().Be(expected);
        grant.Spendable(resolution.At.AddDays(3)).Should().Be(0);
        A.CallTo(() => provider.StopAsync("sub", default)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Portal_Pending_UsesAuthenticatedOwner()
    {
        account.State = "Pending";
        await new OpenPortalUseCase(repository, provider).Handler(account.UserId, new PortalRequest("es"), default);
        A.CallTo(() => provider.PortalAsync("cus", "es", default)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Checkout_ExpiredOffer_DoesNotStartPayment()
    {
        var offers = A.Fake<IPremiumOfferService>();
        A.CallTo(() => offers.Validate("expired")).Returns(null);
        var result = await new CheckoutUseCase(repository, unit, provider, offers, sparks)
            .Handler(account.UserId, new CheckoutRequest("expired", "pt-BR"), default);
        result.Redirect.Should().BeNull();
        A.CallTo(() => provider.CheckoutAsync(A<PremiumAccount>._, default)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Payment_AfterAccountDeletion_DoesNotRestoreBenefits()
    {
        account.State = "Deleted";
        await lifecycle.ApplyAsync(paid, default);
        payments.Should().BeEmpty();
        account.State.Should().Be("Deleted");
    }

    [Fact]
    public async Task Checkout_WhenAccountWasDeleted_DoesNotCreateStripeCustomer()
    {
        var offers = A.Fake<IPremiumOfferService>();
        A.CallTo(() => offers.Validate("valid")).Returns(new PremiumOffer("valid", "USD", 799, now.AddMinutes(5)));
        A.CallTo(() => unit.ExecuteInTransactionAsync(A<Func<CancellationToken, Task<Guid?>>>._, default))
            .ReturnsLazily((Func<CancellationToken, Task<Guid?>> run, CancellationToken ct) => run(ct));

        var result = await new CheckoutUseCase(repository, unit, provider, offers, sparks)
            .Handler(account.UserId, new CheckoutRequest("valid", "en"), default);
        result.Redirect.Should().BeNull();
        A.CallTo(() => provider.CustomerAsync(A<Guid>._, A<CancellationToken>._)).MustNotHaveHappened();
        A.CallTo(() => provider.CheckoutAsync(A<PremiumAccount>._, A<CancellationToken>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Webhook_InvalidSignature_RejectsPayment()
    {
        var stripe = new StripeCheckoutService(Options.Create(new StripeOptions { WebhookSecret = "test" }));
        var accepted = await new BillingWebhookUseCase(stripe, lifecycle)
            .Handler("{}", "t=1000000000,v1=bad", default);
        accepted.Should().BeFalse();
        payments.Should().BeEmpty();
    }
}
