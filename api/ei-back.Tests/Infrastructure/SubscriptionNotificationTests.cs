using ei_back.Core.Application.Service.Email;
using ei_back.Core.Application.Service.Email.Interfaces;
using ei_back.Core.Domain.Entity;
using Microsoft.Extensions.Options;

namespace ei_back.Tests.Infrastructure;

public sealed class SubscriptionNotificationTests
{
    [Theory]
    [InlineData("pt-BR", "Pagamento recuperado")]
    [InlineData("es", "Pago recuperado")]
    [InlineData("en", "Payment recovered")]
    public async Task Recovery_UsesLocalizedSharedLayoutAndStableDeliveryKey(string locale, string subject)
    {
        var sender = A.Fake<IEmailSender>();
        OutgoingEmail? delivered = null;
        A.CallTo(() => sender.SendAsync(A<OutgoingEmail>._, default))
            .Invokes((OutgoingEmail message, CancellationToken _) => delivered = message);
        var service = new SubscriptionNotificationService(sender,
            Options.Create(new AdministrativeNotificationOptions { WebOrigin = "https://game.example" }));

        await service.SendAsync(new SubscriptionNotice
        {
            Key = "recovery-event", UserId = Guid.NewGuid(), Locale = locale, Kind = "Recovered"
        }, "player@example.com", default);

        delivered.Should().NotBeNull();
        delivered!.Recipient.Should().Be("player@example.com");
        delivered.Subject.Should().Contain(subject);
        delivered.TextBody.Should().Contain("750").And.Contain($"/{locale}/settings");
        delivered.HtmlBody.Should().Contain("750").And.Contain($"/{locale}/settings");
        delivered.IdempotencyKey.Should().Be("premium-recovery-event");
    }
}
