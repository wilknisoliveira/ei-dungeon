using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.GameInfo;

public sealed class ListGameInfoUseCase(IGameInfoRepository gameInfoRepository) : IListGameInfoUseCase
{
    public async Task<GameInfoPage> Handler(GameInfoQuery query, CancellationToken cancellationToken)
    {
        if (query.Type is { } type && !CharacterCatalogTypes.Active.Contains(type))
            throw new BadRequestException("Unknown catalog type.");

        var (items, total) = await gameInfoRepository.SearchAsync(query.Type, query.Search?.Trim(),
            (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);
        return new GameInfoPage(items.Select(GameInfoItem.From).ToArray(), total);
    }
}
