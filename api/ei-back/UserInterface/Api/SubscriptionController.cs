using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.Subscription.Dtos;
using ei_back.Core.Application.UseCase.Subscription.Interfaces;
using ei_back.Core.Application.UseCase.User.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ei_back.UserInterface.Api;

[ApiController, Route("api/subscription"), EnableRateLimiting("Authenticated")]
[Authorize(Roles = "CommonUser,PremiumUser"), ResponseCache(NoStore = true)]
public sealed class SubscriptionController(IGetUserIdUseCase user, IGetOfferUseCase offer,
    IGetSubscriptionUseCase status, ICheckoutUseCase checkout, IOpenPortalUseCase portal,
    IAbandonCheckoutUseCase abandon, IBillingWebhookUseCase webhook) : ControllerBase
{
    /// <summary>Returns a temporary regional price in minor units.</summary>
    [HttpGet("offer"), AllowAnonymous, ProducesResponseType(typeof(PremiumOffer), 200)]
    public Task<PremiumOffer> Offer(CancellationToken ct) => offer.Handler(ct);

    /// <summary>Reads the authenticated player's subscription.</summary>
    [HttpGet, ProducesResponseType(typeof(SubscriptionStatus), 200)]
    public Task<SubscriptionStatus> Status(CancellationToken ct) => status.Handler(user.Handler(User), ct);

    /// <summary>Opens Checkout or reports stale terms or an ineligible account.</summary>
    [HttpPost("checkout"), ProducesResponseType(typeof(BillingRedirect), 200), ProducesResponseType(409)]
    public async Task<IActionResult> Checkout(CheckoutRequest request, CancellationToken ct)
    {
        var result = await checkout.Handler(user.Handler(User), request, ct);
        return result.Redirect == null ? Conflict(result.Offer) : Ok(result.Redirect);
    }

    /// <summary>Expires an unpaid open session after the player returns.</summary>
    [HttpPost("abandon"), ProducesResponseType(204)]
    public async Task<IActionResult> Abandon(CancellationToken ct)
    {
        await abandon.Handler(user.Handler(User), ct);
        return NoContent();
    }

    /// <summary>Opens a short-lived customer portal for the authenticated player.</summary>
    [HttpPost("portal"), ProducesResponseType(typeof(BillingRedirect), 200), ProducesResponseType(409)]
    public async Task<IActionResult> Portal(PortalRequest request, CancellationToken ct)
    {
        var result = await portal.Handler(user.Handler(User), request, ct);
        return result == null ? Conflict() : Ok(result);
    }

    /// <summary>Validates signed Stripe events before applying billing changes.</summary>
    [HttpPost("webhook"), AllowAnonymous, DisableRateLimiting, RequestSizeLimit(1048576)]
    [ProducesResponseType(204), ProducesResponseType(400)]
    public async Task<IActionResult> Webhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        return await webhook.Handler(await reader.ReadToEndAsync(ct), Request.Headers["Stripe-Signature"].ToString(), ct)
            ? NoContent() : BadRequest();
    }
}
