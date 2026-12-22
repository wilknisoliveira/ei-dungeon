using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.Subscription.Dtos;
using ei_back.Core.Application.UseCase.Subscription.Interfaces;
using ei_back.Core.Domain.Entity;

namespace ei_back.Core.Application.UseCase.Subscription;

public sealed class GetOfferUseCase(IPremiumOfferService offers) : IGetOfferUseCase
{
    public Task<PremiumOffer> Handler(CancellationToken ct) => offers.GetAsync(ct);
}

public sealed class CheckoutUseCase(IBillingRepository repository, IUnitOfWork unit, IBillingProvider provider,
    IPremiumOfferService offers, ISparkRepository sparks) : ICheckoutUseCase
{
    public async Task<(BillingRedirect? Redirect, PremiumOffer? Offer)> Handler(Guid id, CheckoutRequest request, CancellationToken ct)
    {
        var offer = offers.Validate(request.Token);
        if (offer == null) return (null, await offers.GetAsync(ct));
        var attempt = await unit.ExecuteInTransactionAsync<Guid?>(async token =>
        {
            await repository.LockAsync(id, token);
            if (!await sparks.UserExistsAsync(id, token)) return null;
            var account = await repository.AccountAsync(id, token);
            if (account == null)
            {
                account = new PremiumAccount { UserId = id, CustomerId = await provider.CustomerAsync(id, token) };
                repository.Add(account);
            }

            if (account.State == "Processing")
            {
                if (account.SessionId == null)
                    return account.Currency == offer.Currency ? account.AttemptId : null;
                var existing = await provider.SessionAsync(account.SessionId, false, token);
                if (existing.Status != "expired")
                    return existing.Status == "open" && account.Currency == offer.Currency ? account.AttemptId : null;
            }
            else if (account.State is not ("Free" or "Ended" or "Failed" or "Canceled"))
            {
                if (account.State != "Restored" ||
                    (await repository.PaymentsAsync(id, token)).Any(p => p.Grant.IsPremiumActive(DateTimeOffset.UtcNow))) return null;
            }

            account.Locale = request.Locale is "pt-BR" or "es" ? request.Locale : "en";
            account.Currency = offer.Currency;
            account.State = "Processing";
            account.SubscriptionId = null;
            account.SessionId = null;
            account.AttemptId = Guid.NewGuid();
            return account.AttemptId;
        }, ct);
        if (attempt is null)
            return (null, null);

        // Persist the attempt before contacting Stripe so retries reuse its idempotency key.
        var redirect = await unit.ExecuteInTransactionAsync<BillingRedirect?>(async token =>
        {
            await repository.LockAsync(id, token);
            if (!await sparks.UserExistsAsync(id, token)) return null;
            var account = await repository.AccountAsync(id, token);
            if (account == null || account.State != "Processing" || account.AttemptId != attempt)
                return null;
            var session = account.SessionId is { } sessionId
                ? await provider.SessionAsync(sessionId, false, token)
                : await provider.CheckoutAsync(account, token);
            account.SessionId = session.Id;
            return session.Status == "open" && session.Url != null ? new BillingRedirect(session.Url) : null;
        }, ct);
        return (redirect, null);
    }
}

public sealed class GetSubscriptionUseCase(IBillingRepository repository, IBillingProvider provider) : IGetSubscriptionUseCase
{
    public async Task<SubscriptionStatus> Handler(Guid id, CancellationToken ct)
    {
        var account = await repository.AccountAsync(id, ct);
        if (account is null || account.State == "Deleted") return new("Free");
        if (account.State == "Processing" && account.SessionId != null)
        {
            var session = await provider.SessionAsync(account.SessionId, false, ct);
            return new(session.Status == "expired" ? "Failed" : "Processing", Url: session.Url);
        }
        if (account.State == "Processing") return new("Failed");
        var payments = await repository.PaymentsAsync(id, ct);
        var now = DateTimeOffset.UtcNow;
        var current = payments.FirstOrDefault(x => x.Grant.IsPremiumActive(now));
        var state = current?.Grant.Restored == true ? "Restored" : account.State;
        if (current == null && state == "Restored") state = "Ended";
        if (current == null && state is "Active" or "Canceling") state = "Processing";
        var currency = current?.Currency ?? account.Currency;
        return new(state, currency, currency == "BRL" ? 3990 : 799, current?.Grant.ExpiresAt,
            current?.Grant.Spendable(now), current?.GrantId ?? payments.FirstOrDefault()?.GrantId);
    }
}

public sealed class OpenPortalUseCase(IBillingRepository repository, IBillingProvider provider) : IOpenPortalUseCase
{
    public async Task<BillingRedirect?> Handler(Guid id, PortalRequest request, CancellationToken ct)
    {
        var account = await repository.AccountAsync(id, ct);
        if (account?.State is not ("Active" or "Canceling" or "Pending")) return null;
        return new(await provider.PortalAsync(account.CustomerId, request.Locale, ct));
    }
}

public sealed class AbandonCheckoutUseCase(IBillingRepository repository, IBillingProvider provider, IUnitOfWork unit) : IAbandonCheckoutUseCase
{
    public Task Handler(Guid id, CancellationToken ct) => unit.ExecuteInTransactionAsync(async token =>
    {
        await repository.LockAsync(id, token);
        var account = await repository.AccountAsync(id, token);
        if (account?.State == "Processing" && account.SessionId != null &&
            (await provider.SessionAsync(account.SessionId, true, token)).Status == "expired")
            account.State = "Canceled";
        return true;
    }, ct);
}

public sealed class BillingWebhookUseCase(IBillingProvider provider, ISubscriptionLifecycleService lifecycle) : IBillingWebhookUseCase
{
    public async Task<bool> Handler(string body, string signature, CancellationToken ct)
    {
        try
        {
            var change = await provider.VerifyAsync(body, signature, ct);
            if (change != null) await lifecycle.ApplyAsync(change, ct);
            return true;
        }
        catch (InvalidSignatureException) { return false; }
    }
}
