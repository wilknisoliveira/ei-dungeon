using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.Subscription;
using ei_back.Core.Application.UseCase.Subscription.Dtos;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Context;
using ei_back.Infrastructure.Context.Repository;
using ei_back.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Tests.Infrastructure;

public sealed class AccountDeletionPersistenceTests
{
    [VerificationDatabaseFact]
    public async Task Deletion_WhenStripeFails_RollsBackAndBlocksLaterCheckoutAfterSuccessfulRetry()
    {
        await using var db = VerificationTestSupport.Open();
        var user = new User($"account-deletion-{Guid.NewGuid():N}@example.test", null, UserRole.CommonUser);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var now = DateTimeOffset.UtcNow;
        var account = new PremiumAccount { UserId = user.Id, CustomerId = $"cus_{Guid.NewGuid():N}", State = "Active" };
        var grant = SparkGrant.Paid(user.Id, now, now.AddMonths(1));
        db.Add(account);
        db.Add(new PremiumPayment { UserId = user.Id, GrantId = grant.Id, Grant = grant, PaidAt = now,
            InvoiceId = $"in_{Guid.NewGuid():N}", PaymentIntentId = $"pi_{Guid.NewGuid():N}",
            SubscriptionId = $"sub_{Guid.NewGuid():N}", Currency = "USD" });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var provider = A.Fake<IBillingProvider>();
        A.CallTo(() => provider.CloseAccountAsync(account.CustomerId, default)).ThrowsAsync(new AccountBillingClosureException()).Once();
        using var unit = new UnitOfWork(db);
        var billing = new BillingRepository(db);
        var sparks = new SparkRepository(db);
        var removal = new DeleteUserUseCase(new UserRepository(db), billing, provider, sparks,
            new SubscriptionNoticeOutbox(db), unit);

        Func<Task> delete = () => removal.Handler(user.Id);
        await delete.Should().ThrowAsync<AccountBillingClosureException>();
        (await db.Users.AnyAsync(x => x.Id == user.Id)).Should().BeTrue();
        (await db.SparkGrants.AsNoTracking().SingleAsync(x => x.Id == grant.Id)).Revoked.Should().BeFalse();

        await delete();
        (await db.Users.AnyAsync(x => x.Id == user.Id)).Should().BeFalse();
        (await db.SparkGrants.AsNoTracking().SingleAsync(x => x.Id == grant.Id)).Revoked.Should().BeTrue();
        (await db.Set<PremiumAccount>().AsNoTracking().SingleAsync(x => x.UserId == user.Id)).State.Should().Be("Deleted");

        var offers = A.Fake<IPremiumOfferService>();
        A.CallTo(() => offers.Validate("offer")).Returns(new PremiumOffer("offer", "USD", 799, now.AddMinutes(10)));
        var checkout = await new CheckoutUseCase(billing, unit, provider, offers, sparks)
            .Handler(user.Id, new CheckoutRequest("offer", "en"), default);
        checkout.Redirect.Should().BeNull();
        A.CallTo(() => provider.CheckoutAsync(A<PremiumAccount>._, default)).MustNotHaveHappened();
    }
}
