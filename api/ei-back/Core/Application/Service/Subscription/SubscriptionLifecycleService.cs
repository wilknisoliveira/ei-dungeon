using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;

namespace ei_back.Core.Application.Service.Subscription;

public interface ISubscriptionLifecycleService
{
    Task ApplyAsync(BillingEvent change, CancellationToken ct);
}

public sealed class SubscriptionLifecycleService(IBillingRepository repository, ISparkRepository sparks,
    IUnitOfWork unit, IBillingProvider provider, ISubscriptionNotifications notifications,
    ILogger<SubscriptionLifecycleService> logger) : ISubscriptionLifecycleService
{
    public async Task ApplyAsync(BillingEvent change, CancellationToken ct)
    {
        var owner = await repository.OwnerAsync(change.Customer, change.Intent, ct);
        if (owner == null)
        {
            if (change.Intent != null && change.Customer == null)
                throw new InvalidOperationException("Awaiting invoice reconciliation.");
            return;
        }
        await unit.ExecuteInTransactionAsync(async token =>
        {
            await repository.LockAsync(owner.Value, token);
            if (await repository.ReceivedAsync(change.Id, token)) return false;
            var account = await repository.AccountAsync(owner.Value, token);
            if (account is null || account.State == "Deleted") return false;
            var payments = await repository.PaymentsAsync(owner.Value, token);
            repository.Record(change.Id);
            if (change.Kind == "Paid")
            {
                if (payments.Any(x => x.InvoiceId == change.Invoice || x.PaymentIntentId == change.Intent)) return false;
                if (account.State == "Processing")
                {
                    if (account.SessionId == null)
                        throw new InvalidOperationException("Awaiting Checkout session reconciliation.");
                    var checkout = await provider.SessionAsync(account.SessionId, false, token);
                    if (checkout.SubscriptionId != change.Subscription) return false;
                    account.SubscriptionId = checkout.SubscriptionId;
                }
                if (account.SubscriptionId != change.Subscription || account.Currency != change.Currency) return false;
                await sparks.AcquireLockAsync(token);
                await PayAsync(account, payments, change, token);
            }
            else if (change.Kind == "Failed")
            {
                if (change.Session == account.SessionId && account.State == "Processing") account.State = "Failed";
            }
            else if (change.Intent != null)
            {
                var payment = payments.SingleOrDefault(x => x.PaymentIntentId == change.Intent);
                if (payment == null) throw new InvalidOperationException("Awaiting invoice reconciliation.");
                if (change.Kind == "Fraud")
                {
                    logger.LogWarning("Stripe early fraud warning for Premium period {GrantId}", payment.GrantId);
                    return true;
                }
                await sparks.AcquireLockAsync(token);
                await AdjustAsync(account, payment, payments, change, token);
            }
            else if (change.Subscription != null && account.SubscriptionId == change.Subscription &&
                account.State is "Active" or "Pending" or "Canceling" && change.At >= account.LastPayment)
            {
                await TransitionAsync(account, change, token);
            }
            return true;
        }, ct);
    }

    private void Notify(PremiumAccount account, BillingEvent change, string kind, int days = 0) =>
        notifications.Queue(account.UserId, account.Locale, kind, $"{change.Id}:{kind}", change.At.AddDays(days));

    private async Task TransitionAsync(PremiumAccount account, BillingEvent change, CancellationToken ct)
    {
        if (account.State == change.Kind) return;
        if (change.Kind == "Pending")
        {
            account.FailedAt = change.At;
            Notify(account, change, "Pending");
            Notify(account, change, "Reminder7", 7);
            Notify(account, change, "Reminder12", 12);
        }
        else if (change.Kind == "Ended")
        {
            await notifications.CancelRemindersAsync(account.UserId, ct);
            Notify(account, change, "Ended");
        }
        else if (account.State == "Pending") return;
        else Notify(account, change, change.Kind == "Active" ? "Reversal" : "Canceling");
        account.State = change.Kind;
    }

    private async Task PayAsync(PremiumAccount account, List<PremiumPayment> payments, BillingEvent change, CancellationToken ct)
    {
        var grant = SparkGrant.Paid(account.UserId, change.Start!.Value, change.End!.Value);
        if (payments.Any(x => x.SubscriptionId == change.Subscription && x.Grant.GrantedAt == grant.GrantedAt)) return;
        repository.Add(new PremiumPayment
        {
            Grant = grant, GrantId = grant.Id, UserId = account.UserId, PaidAt = change.At,
            InvoiceId = change.Invoice!, PaymentIntentId = change.Intent!, Currency = change.Currency!,
            SubscriptionId = change.Subscription!, IsFirstPurchase = payments.Count == 0
        });
        if (account.LastPayment >= change.At) return;
        if (account.State == "Pending")
        {
            await notifications.CancelRemindersAsync(account.UserId, ct);
            Notify(account, change, "Recovered");
        }
        if (account.State == "Processing") Notify(account, change, "Welcome");
        account.LastPayment = change.At;
        account.FailedAt = null;
        account.State = "Active";
        if (grant.IsPremiumActive(DateTimeOffset.UtcNow))
            (await sparks.ActiveRequestAsync(account.UserId, ct))?.Close(change.At);
    }

    private async Task AdjustAsync(PremiumAccount account, PremiumPayment payment, List<PremiumPayment> payments,
        BillingEvent change, CancellationToken ct)
    {
        var grant = payment.Grant;
        if (payment.Refunded) return;
        var current = account.SubscriptionId == payment.SubscriptionId && account.LastPayment == payment.PaidAt;
        if (change.Kind == "Refund")
        {
            payment.Refunded = true;
            grant.Revoke();
            if (current && grant.ExpiresAt > change.At)
            {
                await provider.StopAsync(payment.SubscriptionId, ct);
                await notifications.CancelRemindersAsync(account.UserId, ct);
                account.State = "Ended";
            }
            return;
        }

        if (change.Kind == "Dispute")
        {
            if (payment.DisputeId == change.Dispute) return;
            payment.DisputeId = change.Dispute;
            payment.Disputed = true;
            payment.RemainingDuration = grant.IsPremiumActive(change.At) ? grant.ExpiresAt - change.At : TimeSpan.Zero;
            grant.Suspend();
            Notify(account, change, "Dispute");
            if (current)
            {
                await provider.StopAsync(payment.SubscriptionId, ct);
                await notifications.CancelRemindersAsync(account.UserId, ct);
                account.State = "Disputed";
            }
            return;
        }

        if (!payment.Disputed)
        {
            if (payment.DisputeId == change.Dispute) return;
            throw new InvalidOperationException("Awaiting dispute opening.");
        }
        if (payment.DisputeId != change.Dispute) return;
        payment.Disputed = false;
        if (change.Kind == "Won" && payment.RemainingDuration > TimeSpan.Zero)
        {
            var start = payments.Where(x => !x.Grant.Blocked && !x.Grant.Revoked && x.Grant.ExpiresAt > change.At)
                .Select(x => x.Grant.ExpiresAt).DefaultIfEmpty(change.At).Max();
            grant.Restore(start, start + payment.RemainingDuration);
            if (current) account.State = "Restored";
            if (grant.Spendable(DateTimeOffset.UtcNow) > 0)
                (await sparks.ActiveRequestAsync(account.UserId, ct))?.Close(change.At);
        }
        else
        {
            grant.Revoke();
            if (current) account.State = "Ended";
        }
    }
}
