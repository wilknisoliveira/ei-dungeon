using ei_back.Core.Application.Service.Email;
using ei_back.Core.Domain.Entity;
using ei_back.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Services;

public sealed class SubscriptionNoticeWorker(IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<SubscriptionNoticeWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await DeliverDueAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Subscription notification processing failed ({ErrorType})", exception.GetType().Name);
            }
        }
    }

    private async Task DeliverDueAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<EIContext>();
        var sender = scope.ServiceProvider.GetRequiredService<SubscriptionNotificationService>();
        var notices = context.Set<SubscriptionNotice>();
        var now = clock.GetUtcNow();
        var keys = await notices.Where(notice => notice.DueAt <= now && !notice.Canceled && notice.SentAt == null)
            .OrderBy(notice => notice.DueAt).ThenBy(notice => notice.Key).Select(notice => notice.Key)
            .Take(50).ToListAsync(cancellationToken);
        foreach (var key in keys)
        {
            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
                var locked = await notices.FromSqlInterpolated($"""
                    SELECT * FROM subscription_notice WHERE key = {key} AND NOT canceled AND sent_at IS NULL
                    FOR UPDATE SKIP LOCKED
                    """).ToListAsync(cancellationToken);
                if (locked.SingleOrDefault() is not { } notice)
                    continue;

                string? playerEmail = null;
                if (notice.Kind is not ("Dispute" or "Fraud"))
                    playerEmail = await context.Users.Where(user => user.Id == notice.UserId).Select(user => user.Email)
                        .SingleOrDefaultAsync(cancellationToken);

                await sender.SendAsync(notice, playerEmail, cancellationToken);
                notice.SentAt = clock.GetUtcNow();
                await context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning("Subscription notification delivery failed ({ErrorType})", exception.GetType().Name);
            }
            finally
            {
                context.ChangeTracker.Clear();
            }
        }
    }
}
