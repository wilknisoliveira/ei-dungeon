using ei_back.Core.Application.Service.Subscription;
using ei_back.Infrastructure.Services;

namespace ei_back.Infrastructure.Extensions;

public static class PremiumSupportExtensions
{
    public static IServiceCollection AddPremiumSupport(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddDataProtection();
        services.Configure<IpInfoOptions>(configuration.GetSection("IPinfo"));
        services.AddHttpClient<IPlayerCountry, IpInfoLiteClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.ipinfo.io/lite/");
            client.Timeout = TimeSpan.FromSeconds(3);
        });
        services.AddScoped<IPremiumOfferService, PremiumOfferService>();
        services.AddScoped<ei_back.Core.Application.Repository.IPremiumTicketRepository,
            ei_back.Infrastructure.Context.Repository.PremiumTicketRepository>();
        services.AddScoped<ISubscriptionNotifications, SubscriptionNoticeOutbox>();
        services.AddScoped<ei_back.Core.Application.Service.Email.SubscriptionNotificationService>();
        services.AddHostedService<SubscriptionNoticeWorker>();
        return services;
    }
}
