using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.UseCase.GameInfo;

public interface ICharacterCatalogSource
{
    Task<IReadOnlyList<GameInfoCandidate>> PreviewAsync(string source, string? style, int? quantity,
        CancellationToken cancellationToken);
}

public sealed record GameInfoCandidate(InfoType Type, string Value, string Source, string Reference, string? Attribution);
