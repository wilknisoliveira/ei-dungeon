using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Tests.Core.Application.UseCase.User;

public sealed class DeleteUserUseCaseTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IUserRepository _users = A.Fake<IUserRepository>();
    private readonly IBillingRepository _billing = A.Fake<IBillingRepository>();
    private readonly IBillingProvider _provider = A.Fake<IBillingProvider>();
    private readonly ISparkRepository _sparks = A.Fake<ISparkRepository>();
    private readonly ISubscriptionNotifications _notices = A.Fake<ISubscriptionNotifications>();
    private readonly IUnitOfWork _unit = A.Fake<IUnitOfWork>();
    private readonly DeleteUserUseCase _useCase;

    public DeleteUserUseCaseTests()
    {
        _useCase = new(_users, _billing, _provider, _sparks, _notices, _unit);
        A.CallTo(() => _billing.AccountAsync(_userId, default)).Returns(Task.FromResult<PremiumAccount?>(null));
        A.CallTo(() => _unit.ExecuteInTransactionAsync(A<Func<CancellationToken, Task<bool>>>._, default))
            .ReturnsLazily((Func<CancellationToken, Task<bool>> operation, CancellationToken ct) => operation(ct));
    }

    [Fact]
    public async Task Handler_WhenUserNotFound_ThrowsNotFoundException()
    {
        A.CallTo(() => _users.FindByIdAsync(_userId, default))
            .Returns(Task.FromResult<ei_back.Core.Domain.Entity.User?>(null));
        Func<Task> act = () => _useCase.Handler(_userId);
        await act.Should().ThrowAsync<NotFoundException>();
        A.CallTo(() => _provider.CloseAccountAsync(A<string>._, default)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Handler_WithNoStripeCustomer_DeletesUserWithoutCallingStripe()
    {
        ArrangeUser();
        await _useCase.Handler(_userId);
        A.CallTo(() => _users.Delete(_userId)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _provider.CloseAccountAsync(A<string>._, default)).MustNotHaveHappened();
    }

    [Fact]
    public async Task Handler_WhenStripeConfirmsClosure_ThenRevokesBenefitsAndDeletesUser()
    {
        var (account, grant) = ArrangePremium();
        await _useCase.Handler(_userId);
        A.CallTo(() => _billing.LockAsync(_userId, default)).MustHaveHappenedOnceExactly()
            .Then(A.CallTo(() => _provider.CloseAccountAsync(account.CustomerId, default)).MustHaveHappenedOnceExactly())
            .Then(A.CallTo(() => _users.Delete(_userId)).MustHaveHappenedOnceExactly());
        A.CallTo(() => _notices.CancelRemindersAsync(_userId, default)).MustHaveHappenedOnceExactly();
        grant.Revoked.Should().BeTrue();
        account.State.Should().Be("Deleted");
        account.SessionId.Should().BeNull();
    }

    [Fact]
    public async Task Handler_WhenStripeFails_KeepsTheUserAndAllowsARetry()
    {
        var (account, grant) = ArrangePremium();
        A.CallTo(() => _provider.CloseAccountAsync(account.CustomerId, default))
            .ThrowsAsync(new AccountBillingClosureException()).Once();

        Func<Task> act = () => _useCase.Handler(_userId);
        await act.Should().ThrowAsync<AccountBillingClosureException>();
        A.CallTo(() => _users.Delete(_userId)).MustNotHaveHappened();
        account.State.Should().Be("Active");
        account.SessionId.Should().Be("cs_before");
        grant.Revoked.Should().BeFalse();

        await act();
        A.CallTo(() => _users.Delete(_userId)).MustHaveHappenedOnceExactly();
    }

    private void ArrangeUser() =>
        A.CallTo(() => _users.FindByIdAsync(_userId, default))
            .Returns(Task.FromResult<ei_back.Core.Domain.Entity.User?>(new("player@example.test", null, UserRole.CommonUser)));

    private (PremiumAccount Account, SparkGrant Grant) ArrangePremium()
    {
        ArrangeUser();
        var account = new PremiumAccount { UserId = _userId, CustomerId = "cus_test", SessionId = "cs_before", State = "Active" };
        var now = DateTimeOffset.UtcNow;
        var grant = SparkGrant.Paid(_userId, now, now.AddMonths(1));
        A.CallTo(() => _billing.AccountAsync(_userId, default)).Returns(account);
        A.CallTo(() => _billing.PaymentsAsync(_userId, default)).Returns(
            [new PremiumPayment { Grant = grant, GrantId = grant.Id, UserId = _userId,
                InvoiceId = "in_test", PaymentIntentId = "pi_test", SubscriptionId = "sub_test", Currency = "USD" }]);
        return (account, grant);
    }
}
