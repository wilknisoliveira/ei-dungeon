using ei_back.Core.Application.UseCase.GameInfo.Dtos;

namespace ei_back.Core.Application.UseCase.GameInfo.Interfaces;

public interface IListGameInfoUseCase
{
    Task<GameInfoPage> Handler(GameInfoQuery query, CancellationToken cancellationToken);
}

public interface IUpdateGameInfoUseCase
{
    Task<GameInfoItem> Handler(Guid id, GameInfoEdit edit, CancellationToken cancellationToken);
}

public interface IDeleteGameInfoUseCase
{
    Task<GameInfoDeletionResult> Handler(GameInfoDeletion request, CancellationToken cancellationToken);
}

public interface IPreviewGameInfoImportUseCase
{
    Task<IReadOnlyList<GameInfoCandidate>> Handler(GameInfoImportPreview request, CancellationToken cancellationToken);
}

public interface IImportGameInfoUseCase
{
    Task<GameInfoImportResult> Handler(GameInfoImportBatch request, CancellationToken cancellationToken);
}
