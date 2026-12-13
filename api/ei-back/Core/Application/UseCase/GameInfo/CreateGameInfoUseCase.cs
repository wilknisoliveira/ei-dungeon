using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.GameInfo;

public sealed class CreateGameInfoUseCase(IGameInfoRepository gameInfoRepository, IUnitOfWork unitOfWork)
    : ICreateGameInfoUseCase
{
    public Task<IEnumerable<GameInfoDto>> Handler(IEnumerable<GameInfoDto> gameInfoDtos, CancellationToken cancellationToken)
    {
        var items = gameInfoDtos.ToList();
        if (items.Count == 0 || items.Any(item => item is null))
            throw new BadRequestException("At least one catalog entry is required.");

        return unitOfWork.ExecuteInTransactionAsync<IEnumerable<GameInfoDto>>(async ct =>
        {
            await gameInfoRepository.AcquireWriteLockAsync(ct);
            var additions = new List<Domain.Entity.GameInfo>(items.Count);

            foreach (var group in items.GroupBy(item => item.Type))
            {
                var existing = await gameInfoRepository.GetValuesAsync(group.Key, null, ct);
                var keys = new HashSet<string>(existing.Select(GameInfoValidation.Key), StringComparer.OrdinalIgnoreCase);
                foreach (var item in group)
                {
                    var value = item.Value?.Trim();
                    if (GameInfoValidation.GetError(item.Type, value, legacy: true) is { } error)
                        throw new BadRequestException($"Invalid catalog entry ({error}).");

                    if (!keys.Add(GameInfoValidation.Key(value!)))
                        throw new BadRequestException($"The catalog entry already exists: [{item.Type}, {item.Value}].");

                    additions.Add(new(item.Type, value!));
                }
            }

            await gameInfoRepository.CreateRangeAsync(additions, ct);
            return items;
        }, cancellationToken);
    }
}
