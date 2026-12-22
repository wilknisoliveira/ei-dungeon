using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.Subscription.Dtos;

namespace ei_back.Core.Application.UseCase.Subscription.Interfaces;

public interface IGetOfferUseCase { Task<PremiumOffer> Handler(CancellationToken ct); }
public interface ICheckoutUseCase { Task<(BillingRedirect? Redirect, PremiumOffer? Offer)> Handler(Guid id, CheckoutRequest request, CancellationToken ct); }
public interface IGetSubscriptionUseCase { Task<SubscriptionStatus> Handler(Guid id, CancellationToken ct); }
public interface IOpenPortalUseCase { Task<BillingRedirect?> Handler(Guid id, PortalRequest request, CancellationToken ct); }
public interface IAbandonCheckoutUseCase { Task Handler(Guid id, CancellationToken ct); }
public interface IBillingWebhookUseCase { Task<bool> Handler(string body, string signature, CancellationToken ct); }
