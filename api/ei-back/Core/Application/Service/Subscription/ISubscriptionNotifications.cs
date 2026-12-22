namespace ei_back.Core.Application.Service.Subscription;

public interface ISubscriptionNotifications
{
    void Queue(Guid userId, string locale, string kind, string key, DateTimeOffset dueAt);
    Task CancelRemindersAsync(Guid userId, CancellationToken cancellationToken);
}
