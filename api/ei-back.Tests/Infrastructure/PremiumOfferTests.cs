using System.Net;
using System.Net.Http.Json;
using ei_back.Core.Application.Service.Subscription;
using ei_back.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ei_back.Tests.Infrastructure;

public sealed class PremiumOfferTests
{
    [Theory]
    [InlineData("BR", "BRL", 3990)]
    [InlineData("US", "USD", 799)]
    [InlineData(null, "USD", 799)]
    public async Task Offer_BindsDisplayedPriceUntilExpiration(string? countryCode, string currency, int amount)
    {
        var country = A.Fake<IPlayerCountry>();
        var clock = A.Fake<TimeProvider>();
        var now = new DateTimeOffset(2026, 12, 20, 0, 0, 0, TimeSpan.Zero);
        A.CallTo(() => clock.GetUtcNow()).Returns(now);
        A.CallTo(() => country.ResolveAsync(default)).Returns(countryCode);

        var service = new PremiumOfferService(country, new EphemeralDataProtectionProvider(), clock);
        var offer = await service.GetAsync(default);
        offer.Should().BeEquivalentTo(new { Currency = currency, Amount = amount, ExpiresAt = now.AddMinutes(30) });

        A.CallTo(() => country.ResolveAsync(default)).Returns("DE");
        service.Validate(offer.Token).Should().Be(offer);
        A.CallTo(() => country.ResolveAsync(default)).MustHaveHappenedOnceExactly();
        service.Validate(offer.Token + "invalid").Should().BeNull();

        A.CallTo(() => clock.GetUtcNow()).Returns(now.AddMinutes(30));
        service.Validate(offer.Token).Should().BeNull();
    }

    [Fact]
    public async Task Country_UsesTrustedAddressAndCachesSuccessfulResponse()
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse("8.8.8.8");
        context.Request.Headers["X-Forwarded-For"] = "1.2.3.4";
        using var handler = new CountryHandler();
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.ipinfo.io/lite/") };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var country = new IpInfoLiteClient(client, new HttpContextAccessor { HttpContext = context }, cache,
            Options.Create(new IpInfoOptions { Token = "test-token" }), NullLogger<IpInfoLiteClient>.Instance);

        (await country.ResolveAsync(default)).Should().Be("BR");
        (await country.ResolveAsync(default)).Should().Be("BR");
        handler.Calls.Should().Be(1);
        context.Connection.RemoteIpAddress = IPAddress.Parse("1.1.1.1");
        (await country.ResolveAsync(default)).Should().BeNull();
        handler.Calls.Should().Be(2);
    }

    private sealed class CountryHandler : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            request.Headers.Authorization?.Parameter.Should().Be("test-token");
            return Task.FromResult(request.RequestUri?.AbsolutePath == "/lite/8.8.8.8"
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { country_code = "BR" }) }
                : new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }
}
