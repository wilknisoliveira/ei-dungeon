using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.GameInfo;

public sealed class PreviewGameInfoImportUseCase(ICharacterCatalogSource catalogSource) : IPreviewGameInfoImportUseCase
{
    public Task<IReadOnlyList<GameInfoCandidate>> Handler(GameInfoImportPreview request, CancellationToken cancellationToken)
    {
        if (request.Source != "skeeto")
            throw new BadRequestException("Unknown catalog source.");

        return catalogSource.PreviewAsync(request.Source, request.Style, request.Quantity, cancellationToken);
    }
}
