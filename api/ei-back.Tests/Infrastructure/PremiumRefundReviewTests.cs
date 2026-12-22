using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.SupportTicket;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;

namespace ei_back.Tests.Infrastructure;

public sealed class PremiumRefundReviewTests
{
    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public async Task Review_UsesRequestDateInSaoPauloAndSeparatesPaidUsage(int dayOffset, bool withinWindow)
    {
        var owner = Guid.NewGuid();
        var paidAt = new DateTimeOffset(2026, 12, 20, 1, 0, 0, TimeSpan.Zero);
        var requestAt = new DateTimeOffset(2026, 12, 20, 2, 59, 59, TimeSpan.Zero).AddDays(dayOffset);
        var reviewAt = requestAt.AddDays(2);
        var grant = SparkGrant.Paid(owner, paidAt, paidAt.AddMonths(1));
        var ticket = new SupportTicket(owner, "Refund request", SupportTicketType.Payments, "Refund, please", "en", requestAt);
        typeof(SupportTicket).GetProperty(nameof(SupportTicket.Owner))!
            .SetValue(ticket, new User("player@example.test", null, UserRole.CommonUser));
        ticket.AttachPayment(grant.Id, 0);
        grant.Reserve(Guid.NewGuid(), Guid.NewGuid(), SparkOperationKind.CreateGame, null, reviewAt.AddMinutes(2), reviewAt);
        var repository = A.Fake<ISupportTicketRepository>();
        var payments = A.Fake<IPremiumTicketRepository>();
        var clock = A.Fake<TimeProvider>();
        A.CallTo(() => repository.GetAsync(ticket.Id, null, default)).Returns(ticket);
        A.CallTo(() => clock.GetUtcNow()).Returns(reviewAt);
        A.CallTo(() => payments.FindAsync(owner, grant.Id, default)).Returns(new PremiumPayment
        {
            Grant = grant, GrantId = grant.Id, UserId = owner, InvoiceId = "invoice", PaymentIntentId = "intent",
            SubscriptionId = "subscription", Currency = "BRL", PaidAt = paidAt
        });

        var result = await new GetAdministrativeSupportTicketUseCase(repository, payments, clock).Handler(ticket.Id, default);
        result.Payment.Should().BeEquivalentTo(new { WithinWindow = withinWindow, Reserved = true, UsedAtRequest = 0, UsedNow = 0 });
        grant.Confirm(Guid.NewGuid());
        var updated = await new GetAdministrativeSupportTicketUseCase(repository, payments, clock).Handler(ticket.Id, default);
        updated.Payment.Should().BeEquivalentTo(new { WithinWindow = withinWindow, Reserved = false, UsedAtRequest = 0, UsedNow = 1 });
    }
}
