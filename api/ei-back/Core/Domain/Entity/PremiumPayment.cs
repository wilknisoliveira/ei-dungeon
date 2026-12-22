namespace ei_back.Core.Domain.Entity;

public sealed class PremiumAccount
{
    public Guid UserId { get; init; }
    public string CustomerId { get; set; } = "";
    public string? SubscriptionId { get; set; }
    public string? SessionId { get; set; }
    public string Locale { get; set; } = "en";
    public string Currency { get; set; } = "";
    public string State { get; set; } = "Free";
    public Guid AttemptId { get; set; } = Guid.NewGuid();
    public DateTimeOffset? FailedAt { get; set; }
    public DateTimeOffset? LastPayment { get; set; }
}

public sealed class PremiumPayment
{
    public Guid GrantId { get; init; }
    public Guid UserId { get; init; }
    public required string InvoiceId { get; init; }
    public required string PaymentIntentId { get; init; }
    public required string SubscriptionId { get; init; }
    public required string Currency { get; init; }
    public DateTimeOffset PaidAt { get; init; }
    public bool IsFirstPurchase { get; init; }
    public bool Refunded { get; set; }
    public bool Disputed { get; set; }
    public string? DisputeId { get; set; }
    public TimeSpan RemainingDuration { get; set; }
    public SparkGrant Grant { get; init; } = null!;
}

public sealed class BillingReceipt
{
    public required string Id { get; init; }
}
