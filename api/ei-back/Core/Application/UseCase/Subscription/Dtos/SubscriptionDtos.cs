namespace ei_back.Core.Application.UseCase.Subscription.Dtos;

public sealed record CheckoutRequest(string Token, string Locale);
public sealed record PortalRequest(string Locale);
public sealed record BillingRedirect(string Url);
public sealed record SubscriptionStatus(string State, string? Currency = null, int? Amount = null,
    DateTimeOffset? ExpiresAt = null, int? Remaining = null, Guid? PeriodId = null, string? Url = null);
