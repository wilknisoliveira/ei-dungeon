namespace ei_back.Core.Domain.Entity;

public sealed class SubscriptionNotice
{
    public required string Key { get; init; }
    public required Guid UserId { get; init; }
    public required string Locale { get; init; }
    public required string Kind { get; init; }
    public DateTimeOffset DueAt { get; init; }
    public DateTimeOffset? SentAt { get; set; }
    public bool Canceled { get; set; }
}
