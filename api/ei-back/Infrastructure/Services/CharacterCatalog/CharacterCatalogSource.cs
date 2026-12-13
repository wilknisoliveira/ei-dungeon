using ei_back.Core.Application.UseCase.GameInfo;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Infrastructure.Services.CharacterCatalog;

public sealed class CharacterCatalogSource : ICharacterCatalogSource
{
    private const string SkeetoReference = "https://github.com/skeeto/fantasyname/tree/e5a475287902457dac09284fb681c13dfdd96715";

    public Task<IReadOnlyList<GameInfoCandidate>> PreviewAsync(string source, string? style, int? quantity,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (source != "skeeto")
            throw new BadRequestException("Unknown catalog source.");

        var count = quantity ?? 20;
        if (count is < 1 or > 100 || style is not (null or "soft" or "sturdy" or "flowing"))
            throw new BadRequestException("Choose a supported name style and a quantity from 1 to 100.");

        IReadOnlyList<GameInfoCandidate> candidates = SkeetoNameGenerator.Generate(style, count)
            .Select(name => new GameInfoCandidate(InfoType.CharacterName, name, "skeeto", SkeetoReference, null))
            .ToArray();
        return Task.FromResult(candidates);
    }
}
