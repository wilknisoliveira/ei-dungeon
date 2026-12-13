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
        var source = new CharacterCatalogSource();

        var items = await source.PreviewAsync("skeeto", style, 100, CancellationToken.None);

        items.Should().HaveCount(100);
        items.Select(i => i.Value).Should().OnlyHaveUniqueItems();
        items.Should().OnlyContain(i => i.Type == InfoType.CharacterName && i.Value.Length >= 4 && i.Value.Length <= 50);
    }

    [Theory]
    [InlineData("ipip")]
    [InlineData("srd")]
    public async Task Preview_RetiredSource_ReturnsBadRequest(string source)
    {
        var catalog = new CharacterCatalogSource();

        var preview = () => catalog.PreviewAsync(source, null, null, CancellationToken.None);

        await preview.Should().ThrowAsync<BadRequestException>();
    }
}
