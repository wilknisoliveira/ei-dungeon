using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.GameInfo;

public sealed class DeleteGameInfoUseCase(IGameInfoRepository gameInfoRepository, IUnitOfWork unitOfWork)
    : IDeleteGameInfoUseCase
{
    public Task<GameInfoDeletionResult> Handler(GameInfoDeletion request, CancellationToken cancellationToken)
    {
        if (request.Ids.Contains(Guid.Empty))
            throw new BadRequestException("Catalog entry IDs must be non-empty.");

        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await gameInfoRepository.AcquireWriteLockAsync(ct);
            var deleted = await gameInfoRepository.DeleteSelectedAsync(request.Ids.Distinct().ToArray(), ct);
            return new GameInfoDeletionResult(deleted);
        }, cancellationToken);
    }
}
