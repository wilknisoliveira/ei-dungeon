using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.Subscription;
using ei_back.Core.Application.UseCase.Subscription.Interfaces;
using ei_back.Infrastructure.Context.Repository;
using ei_back.Infrastructure.Services;

namespace ei_back.Infrastructure.Extensions;

public static class PremiumBillingExtensions
{
    public static IServiceCollection AddPremiumBilling(this IServiceCollection services)
    {
        services.AddOptions<StripeOptions>().BindConfiguration("Stripe");
        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IBillingProvider, StripeCheckoutService>();
        services.AddScoped<ISubscriptionLifecycleService, SubscriptionLifecycleService>();
        services.AddScoped<IGetOfferUseCase, GetOfferUseCase>();
        services.AddScoped<ICheckoutUseCase, CheckoutUseCase>();
        services.AddScoped<IOpenPortalUseCase, OpenPortalUseCase>();
        services.AddScoped<IGetSubscriptionUseCase, GetSubscriptionUseCase>();
        services.AddScoped<IAbandonCheckoutUseCase, AbandonCheckoutUseCase>();
        services.AddScoped<IBillingWebhookUseCase, BillingWebhookUseCase>();
        return services;
    }
}
