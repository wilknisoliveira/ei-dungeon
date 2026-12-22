using ei_back.Core.Application.Service.Subscription;
using System.Net;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Core.Domain.Entity;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace ei_back.Infrastructure.Services;

public sealed class StripeOptions
{
    public string SecretKey { get; set; } = "";
    public string WebhookSecret { get; set; } = "";
    public string BrlPriceId { get; set; } = "";
    public string UsdPriceId { get; set; } = "";
    public string SiteUrl { get; set; } = "";
}

public sealed class StripeCheckoutService(IOptions<StripeOptions> settings, Stripe.IHttpClient? stripeHttpClient = null)
    : IBillingProvider
{
    private readonly StripeOptions options = settings.Value;
    private StripeClient? client;
    private StripeClient Client => client ??= new StripeClient(options.SecretKey, httpClient: stripeHttpClient);

    private string ReturnUrl(string locale)
    {
        if (locale is not ("en" or "pt-BR" or "es")) locale = "en";
        return $"{options.SiteUrl.TrimEnd('/')}/{locale}/premium/return";
    }

    public async Task<string> CustomerAsync(Guid userId, CancellationToken ct) =>
        (await Client.V1.Customers.CreateAsync(new CustomerCreateOptions(),
            new RequestOptions { IdempotencyKey = $"ei-customer-{userId}" }, ct)).Id;

    public async Task<CheckoutSession> CheckoutAsync(PremiumAccount account, CancellationToken ct)
    {
        var id = account.Currency == "BRL" ? options.BrlPriceId : options.UsdPriceId;
        var price = await Client.V1.Prices.GetAsync(id, cancellationToken: ct);
        if (!price.Active || price.Currency != account.Currency.ToLowerInvariant() ||
            price.UnitAmount != (account.Currency == "BRL" ? 3990 : 799) ||
            price.Recurring?.Interval != "month" || price.Recurring.IntervalCount != 1)
            throw new InvalidOperationException("Invalid monthly price.");
        var url = ReturnUrl(account.Locale);
        var suffix = string.Concat(account.AttemptId.ToByteArray().Take(8).Select(x => (char)('a' + x % 26)));
        var session = await Client.V1.Checkout.Sessions.CreateAsync(new SessionCreateOptions
        {
            Mode = "subscription", Customer = account.CustomerId, ClientReferenceId = account.UserId.ToString(),
            IntegrationIdentifier = $"eidungeon_{suffix}", Currency = price.Currency,
            LineItems = [new() { Price = id, Quantity = 1 }],
            AllowedPaymentMethodTypes = ["card"],
            AdaptivePricing = new() { Enabled = false },
            SubscriptionData = new() { BillingMode = new() { Type = "flexible" } },
            SuccessUrl = url, CancelUrl = url + "?canceled=true"
        }, new RequestOptions { IdempotencyKey = $"ei-checkout-{account.AttemptId}" }, ct);
        return Map(session);
    }

    private static CheckoutSession Map(Session s) => new(s.Id, s.Status, s.Url, s.SubscriptionId);

    public async Task<CheckoutSession> SessionAsync(string id, bool abandon, CancellationToken ct)
    {
        var session = await Client.V1.Checkout.Sessions.GetAsync(id, cancellationToken: ct);
        if (abandon && session.Status == "open")
            session = await Client.V1.Checkout.Sessions.ExpireAsync(id, cancellationToken: ct);
        return Map(session);
    }

    public async Task<string> PortalAsync(string customer, string locale, CancellationToken ct) =>
        (await Client.V1.BillingPortal.Sessions.CreateAsync(new()
        {
            Customer = customer, ReturnUrl = ReturnUrl(locale) + "?portal=true"
        }, cancellationToken: ct)).Url;

    public async Task StopAsync(string subscriptionId, CancellationToken ct)
    {
        var subscription = await Client.V1.Subscriptions.GetAsync(subscriptionId, cancellationToken: ct);
        if (subscription.Status is not ("canceled" or "incomplete_expired"))
            await Client.V1.Subscriptions.CancelAsync(subscriptionId, new() { InvoiceNow = false, Prorate = false },
                cancellationToken: ct);
    }

    public async Task CloseAccountAsync(string customerId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.SecretKey) || string.IsNullOrWhiteSpace(customerId))
            throw new AccountBillingClosureException();

        try
        {
            // Include sessions still open at Stripe even if their creation response never reached the database.
            var openSessions = new List<string>();
            await foreach (var session in Client.V1.Checkout.Sessions.ListAutoPagingAsync(
                               new() { Customer = customerId, Status = "open" }, cancellationToken: ct))
                openSessions.Add(session.Id);

            foreach (var id in openSessions)
            {
                try
                {
                    await Client.V1.Checkout.Sessions.ExpireAsync(id, cancellationToken: ct);
                }
                catch (StripeException exception) when (exception.HttpStatusCode == HttpStatusCode.BadRequest)
                {
                    var latest = await Client.V1.Checkout.Sessions.GetAsync(id, cancellationToken: ct);
                    if (latest.Status is not ("complete" or "expired"))
                        throw;
                }
            }

            // A Checkout can complete while it is being expired. Read subscriptions after closing sessions.
            await foreach (var subscription in Client.V1.Subscriptions.ListAutoPagingAsync(
                               new() { Customer = customerId, Status = "all" }, cancellationToken: ct))
            {
                if (subscription.Status is not ("canceled" or "incomplete_expired"))
                    await StopAsync(subscription.Id, ct);
            }
        }
        catch (Exception exception) when (!ct.IsCancellationRequested &&
            exception is StripeException or HttpRequestException or OperationCanceledException)
        {
            // Keep provider response details out of the API and its exception logs.
            throw new AccountBillingClosureException();
        }
    }

    public async Task<BillingEvent?> VerifyAsync(string body, string signature, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(options.WebhookSecret)) throw new InvalidSignatureException();
        Event e;
        try { e = EventUtility.ConstructEvent(body, signature, options.WebhookSecret); }
        catch (Exception ex) when (ex is StripeException or FormatException or ArgumentException)
        {
            throw new InvalidSignatureException();
        }
        var at = new DateTimeOffset(e.Created);
        switch (e.Data.Object)
        {
            case Session s when e.Type is "checkout.session.expired" or "checkout.session.async_payment_failed":
                return new(e.Id, "Failed", at, s.CustomerId, Session: s.Id);
            case Session s when e.Type is "checkout.session.completed" or "checkout.session.async_payment_succeeded":
                if (s.Mode != "subscription" || s.PaymentStatus != "paid") return null;
                return await PaidAsync(e.Id, s.InvoiceId, ct);
            case Invoice i when e.Type == "invoice.paid":
                return await PaidAsync(e.Id, i.Id, ct);
            case Invoice i when e.Type == "invoice.payment_failed" && i.BillingReason == "subscription_cycle":
                if ((await Client.V1.Invoices.GetAsync(i.Id, cancellationToken: ct)).Status != "open") return null;
                return new(e.Id, "Pending", at, i.CustomerId, i.Parent?.SubscriptionDetails?.SubscriptionId, Invoice: i.Id);
            case Stripe.Subscription s when e.Type is "customer.subscription.updated" or "customer.subscription.deleted"
                or "customer.subscription.paused" or "customer.subscription.resumed":
                var current = await Client.V1.Subscriptions.GetAsync(s.Id, cancellationToken: ct);
                var kind = current.Status switch
                {
                    "canceled" or "unpaid" => "Ended",
                    "paused" or "past_due" => "Pending",
                    "active" => current.CancelAtPeriodEnd || current.CancelAt != null ? "Canceling" : "Active",
                    _ => null
                };
                return kind == null ? null : new(e.Id, kind, at, current.CustomerId, s.Id);
            case Charge c when e.Type == "charge.refunded" && c.Refunded && c.AmountRefunded == c.Amount:
                return new(e.Id, "Refund", at, c.CustomerId, Intent: c.PaymentIntentId);
            case Dispute d when e.Type is "charge.dispute.created" or "charge.dispute.closed":
                if (d.Status.StartsWith("warning_")) return null;
                return new(e.Id, d.Status switch { "won" => "Won", "lost" => "Lost", _ => "Dispute" },
                    at, Intent: d.PaymentIntentId, Dispute: d.Id);
            case Stripe.Radar.EarlyFraudWarning f when e.Type == "radar.early_fraud_warning.created":
                return new(e.Id, "Fraud", at, Intent: f.PaymentIntentId);
            default: return null;
        }
    }

    private async Task<BillingEvent?> PaidAsync(string eventId, string invoiceId, CancellationToken ct)
    {
        var invoice = await Client.V1.Invoices.GetAsync(invoiceId, new() { Expand = ["payments"] }, cancellationToken: ct);
        var subscription = invoice.Parent?.SubscriptionDetails?.SubscriptionId;
        var currency = invoice.Currency.ToUpperInvariant();
        var expected = currency == "BRL" ? options.BrlPriceId : options.UsdPriceId;
        if (subscription == null || currency is not ("USD" or "BRL") || invoice.Status != "paid" ||
            invoice.AmountPaid != (currency == "BRL" ? 3990 : 799)) return null;
        var line = invoice.Lines.Data.SingleOrDefault(x => x.Pricing?.PriceDetails?.PriceId == expected && x.Quantity == 1);
        if (line == null || invoice.BillingReason is not ("subscription_create" or "subscription_cycle")) return null;
        var intent = invoice.Payments.Data.Single(x => x.Status == "paid").Payment.PaymentIntentId;
        if (string.IsNullOrEmpty(intent)) return null;
        var paidAt = invoice.StatusTransitions.PaidAt!.Value;
        var start = line.Period.Start;
        var end = line.Period.End;
        // Stripe settles the failed invoice before issuing the offsetting resumption invoice.
        // Retry the event while paused so the grant uses the verified new billing anchor.
        if (invoice.BillingReason == "subscription_cycle")
        {
            var live = await Client.V1.Subscriptions.GetAsync(subscription, cancellationToken: ct);
            if (live.Status == "paused" && paidAt < end)
                throw new InvalidOperationException("Awaiting automatic subscription resumption.");
            var item = live.Items.Data.Single(x => x.Price.Id == expected);
            if (item.CurrentPeriodStart > start && item.CurrentPeriodStart < end &&
                item.CurrentPeriodStart >= paidAt.AddMinutes(-5))
            {
                start = item.CurrentPeriodStart;
                end = item.CurrentPeriodEnd;
            }
        }
        return new(eventId, "Paid", paidAt, invoice.CustomerId, subscription,
            Invoice: invoice.Id, Intent: intent, Currency: currency, Start: start, End: end);
    }
}
