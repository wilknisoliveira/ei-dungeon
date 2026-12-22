namespace ei_back.Core.Application.Service.Subscription;

public sealed record PremiumOffer(string Token, string Currency, int Amount, DateTimeOffset ExpiresAt);

public interface IPremiumOfferService
{
    Task<PremiumOffer> GetAsync(CancellationToken cancellationToken);
    PremiumOffer? Validate(string token);
}
