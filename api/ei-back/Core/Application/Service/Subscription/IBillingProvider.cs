using ei_back.Core.Domain.Entity;

namespace ei_back.Core.Application.Service.Subscription;

public record CheckoutSession(string Id, string Status, string? Url, string? SubscriptionId);
public record BillingEvent(string Id, string Kind, DateTimeOffset At, string? Customer = null,
    string? Subscription = null, string? Session = null, string? Invoice = null, string? Intent = null,
    string? Currency = null, DateTimeOffset? Start = null, DateTimeOffset? End = null, string? Dispute = null);

public interface IBillingProvider
{
    Task<string> CustomerAsync(Guid userId, CancellationToken ct);
    Task<CheckoutSession> CheckoutAsync(PremiumAccount account, CancellationToken ct);
    Task<CheckoutSession> SessionAsync(string id, bool abandon, CancellationToken ct);
    Task<string> PortalAsync(string customer, string locale, CancellationToken ct);
    Task<BillingEvent?> VerifyAsync(string body, string signature, CancellationToken ct);
    Task StopAsync(string subscriptionId, CancellationToken ct);
    Task CloseAccountAsync(string customerId, CancellationToken ct);
}

public sealed class InvalidSignatureException : Exception;
