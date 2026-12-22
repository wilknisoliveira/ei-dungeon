using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using ei_back.Core.Application.Service.Subscription;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace ei_back.Infrastructure.Services;

public sealed class IpInfoOptions
{
    public string Token { get; init; } = "";
}

public sealed class IpInfoLiteClient(HttpClient client, IHttpContextAccessor context, IMemoryCache cache,
    IOptions<IpInfoOptions> options, ILogger<IpInfoLiteClient> logger) : IPlayerCountry
{
    public async Task<string?> ResolveAsync(CancellationToken cancellationToken)
    {
        // Forwarded headers middleware accepts the client address only from a trusted proxy.
        var address = context.HttpContext?.Connection.RemoteIpAddress;
        if (address is null || IPAddress.IsLoopback(address) || string.IsNullOrWhiteSpace(options.Value.Token))
            return null;

        var ip = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        var key = ("IPinfo Lite", ip);
        if (cache.TryGetValue<string>(key, out var cached))
            return cached;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Uri.EscapeDataString(ip.ToString()));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.Token);
            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return null;

            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (!json.RootElement.TryGetProperty("country_code", out var country) || country.ValueKind != JsonValueKind.String)
                return null;

            var code = country.GetString();
            if (code is not { Length: 2 } || !code.All(char.IsAsciiLetterUpper))
                return null;

            cache.Set(key, code, TimeSpan.FromHours(24));
            return code;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested
            && exception is HttpRequestException or OperationCanceledException or JsonException)
        {
            logger.LogWarning("IPinfo Lite lookup failed ({ErrorType})", exception.GetType().Name);
            return null;
        }
    }
}
