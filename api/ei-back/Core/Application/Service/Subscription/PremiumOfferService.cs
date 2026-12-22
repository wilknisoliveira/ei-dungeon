using System.Globalization;
using Microsoft.AspNetCore.DataProtection;

namespace ei_back.Core.Application.Service.Subscription;

public interface IPlayerCountry
{
    Task<string?> ResolveAsync(CancellationToken cancellationToken);
}

public sealed class PremiumOfferService(IPlayerCountry country, IDataProtectionProvider protection, TimeProvider clock)
    : IPremiumOfferService
{
    private readonly IDataProtector _protector = protection.CreateProtector("EI Dungeon Premium offer v1");

    public async Task<PremiumOffer> GetAsync(CancellationToken cancellationToken)
    {
        var currency = await country.ResolveAsync(cancellationToken) == "BR" ? "BRL" : "USD";
        var expires = clock.GetUtcNow().AddMinutes(30);
        var token = _protector.Protect(FormattableString.Invariant($"{currency}:{expires.ToUnixTimeSeconds()}"));
        return new PremiumOffer(token, currency, Amount(currency), expires);
    }

    public PremiumOffer? Validate(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048)
            return null;

        string payload;
        try
        {
            payload = _protector.Unprotect(token);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }

        var fields = payload.Split(':');
        if (fields.Length != 2 || fields[0] is not ("BRL" or "USD")
            || !long.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var expires)
            || expires <= clock.GetUtcNow().ToUnixTimeSeconds() || expires > clock.GetUtcNow().AddMinutes(30).ToUnixTimeSeconds())
            return null;

        return new PremiumOffer(token, fields[0], Amount(fields[0]), DateTimeOffset.FromUnixTimeSeconds(expires));
    }

    private static int Amount(string currency) => currency == "BRL" ? 3990 : 799;
}
