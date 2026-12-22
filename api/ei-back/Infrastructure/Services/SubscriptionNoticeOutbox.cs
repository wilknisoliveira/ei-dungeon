using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Domain.Entity;
using ei_back.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Services;

public sealed class SubscriptionNoticeOutbox(EIContext context) : ISubscriptionNotifications
{
    public void Queue(Guid userId, string locale, string kind, string key, DateTimeOffset dueAt)
    {
        var notices = context.Set<SubscriptionNotice>();
        if (!notices.Local.Any(notice => notice.Key == key))
            notices.Add(new SubscriptionNotice { UserId = userId, Locale = locale, Kind = kind, Key = key, DueAt = dueAt });
    }

    public async Task CancelRemindersAsync(Guid userId, CancellationToken cancellationToken)
    {
        var notices = context.Set<SubscriptionNotice>();
        await notices.Where(notice => notice.UserId == userId && notice.SentAt == null
                && !notice.Canceled && (notice.Kind == "Reminder7" || notice.Kind == "Reminder12"))
            .ExecuteUpdateAsync(update => update.SetProperty(notice => notice.Canceled, true), cancellationToken);
        foreach (var notice in notices.Local.Where(notice => notice.UserId == userId && notice.SentAt == null
                     && (notice.Kind == "Reminder7" || notice.Kind == "Reminder12")))
            notice.Canceled = true;
    }
}
