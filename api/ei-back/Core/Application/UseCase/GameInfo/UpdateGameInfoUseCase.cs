using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.GameInfo;

public sealed class UpdateGameInfoUseCase(IGameInfoRepository gameInfoRepository, IUnitOfWork unitOfWork)
    : IUpdateGameInfoUseCase
{
    public Task<GameInfoItem> Handler(Guid id, GameInfoEdit edit, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await gameInfoRepository.AcquireWriteLockAsync(ct);
            var entry = await gameInfoRepository.FindByIdAsync(id, ct)
                ?? throw new NotFoundException("Catalog entry was not found.");
            var type = edit.Type ?? entry.Type;
            var value = edit.Value?.Trim();
            if (GameInfoValidation.GetError(type, value) is { } error)
                throw new BadRequestException($"Invalid catalog entry ({error}).");
            if (!GameInfoValidation.IsSourceValid(type, entry.Source, entry.Reference, entry.Attribution))
                throw new BadRequestException("The selected type does not match the entry's source.");

            if (type == entry.Type && value == entry.Value)
                return GameInfoItem.From(entry);

            var existing = await gameInfoRepository.GetValuesAsync(type, id, ct);
            var key = GameInfoValidation.Key(value!);
            if (existing.Any(candidate => string.Equals(GameInfoValidation.Key(candidate), key,
                StringComparison.OrdinalIgnoreCase)))
                throw new BadRequestException("This value already exists for the selected catalog type.");

            entry.Edit(type, value!);
            return GameInfoItem.From(entry);
        }, cancellationToken);
}
