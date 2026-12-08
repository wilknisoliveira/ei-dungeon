using System.Net;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;
using ei_back.Infrastructure.Services.CharacterCatalog;
using FluentAssertions;
using Xunit;

namespace ei_back.Tests.Infrastructure;

public class CharacterCatalogSourceTests
{
    [Theory]
    [InlineData("soft")]
    [InlineData("sturdy")]
    [InlineData("flowing")]
    public async Task Preview_SkeetoStyle_ReturnsDistinctUsableNames(string style)
    {
        using var client = new HttpClient(new StubHandler(_ => throw new InvalidOperationException()));
        var source = new CharacterCatalogSource(client);

        var items = await source.PreviewAsync("skeeto", style, 100, CancellationToken.None);

        items.Should().HaveCount(100);
        items.Select(i => i.Value).Should().OnlyHaveUniqueItems();
        items.Should().OnlyContain(i => i.Type == InfoType.CharacterName && i.Value.Length >= 4 && i.Value.Length <= 50);
    }

    [Fact]
    public async Task Preview_IpipList_ExtractsUniquePlainTextAndKeepsSource()
    {
        using var client = new HttpClient(new StubHandler(request =>
        {
            request.RequestUri!.Host.Should().Be("ipip.ori.org");
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                    <tr><td>&nbsp;</td><td>Don&#39;t talk a lot.</td></tr>
                    <tr><td>&nbsp;</td><td>Don&#39;t talk a lot.</td></tr>
                    <tr><td>&nbsp;</td><td><b>Study scale</b></td></tr>
                    """)
            };
        }));
        var source = new CharacterCatalogSource(client);

        var items = await source.PreviewAsync("ipip", null, null, CancellationToken.None);

        var item = items.Should().ContainSingle().Subject;
        item.Value.Should().Be("Don't talk a lot.");
        item.Type.Should().Be(InfoType.PersonalityTrait);
        item.Reference.Should().StartWith("https://ipip.ori.org/");
    }

    [Fact]
    public async Task Preview_SrdDocument_IncludesReleaseAttribution()
    {
        using var client = new HttpClient(new StubHandler(_ => throw new InvalidOperationException()));
        var source = new CharacterCatalogSource(client);

        var items = await source.PreviewAsync("srd", null, null, CancellationToken.None);

        items.Should().HaveCount(4);
        items.Should().OnlyContain(i => i.Type == InfoType.Background);
        items.Select(i => i.Attribution).Should().OnlyContain(attribution =>
            attribution != null && attribution.Contains("creativecommons.org/licenses/by/4.0/legalcode"));
    }

    [Fact]
    public async Task Preview_IpipUnavailable_ReturnsGatewayError()
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.BadGateway)));
        var source = new CharacterCatalogSource(client);

        var preview = () => source.PreviewAsync("ipip", null, null, CancellationToken.None);

        await preview.Should().ThrowAsync<BadGatewayException>();
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(send(request));
    }
}
