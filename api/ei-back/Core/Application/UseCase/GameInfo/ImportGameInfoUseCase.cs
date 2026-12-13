using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.GameInfo.Dtos;
using ei_back.Core.Application.UseCase.GameInfo.Interfaces;
using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.UseCase.GameInfo;

public sealed class ImportGameInfoUseCase(IGameInfoRepository gameInfoRepository, IUnitOfWork unitOfWork)
    : IImportGameInfoUseCase
{
    public Task<GameInfoImportResult> Handler(GameInfoImportBatch request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await gameInfoRepository.AcquireWriteLockAsync(ct);
            var known = new Dictionary<InfoType, HashSet<string>>();
            var additions = new List<Domain.Entity.GameInfo>();
            var skipped = new List<GameInfoImportSkip>();

            for (var index = 0; index < request.Items.Length; index++)
            {
                var item = request.Items[index];
                if (item is null || !Enum.TryParse<InfoType>(item.Type, true, out var type) || !CharacterCatalogTypes.Active.Contains(type))
                {
                    skipped.Add(new(index, "invalid_type"));
                    continue;
                }

                var value = item.Value?.Trim();
                var error = GameInfoValidation.GetError(type, value);
                if (error is null && (item.Source is not (null or "skeeto") ||
                    !GameInfoValidation.IsSourceValid(type, item.Source, item.Reference, item.Attribution)))
                    error = "invalid_source";

                if (error is not null)
                {
                    skipped.Add(new(index, error));
                    continue;
                }

                if (!known.TryGetValue(type, out var keys))
                {
                    var existing = await gameInfoRepository.GetValuesAsync(type, null, ct);
                    keys = new HashSet<string>(existing.Select(GameInfoValidation.Key), StringComparer.OrdinalIgnoreCase);
                    known.Add(type, keys);
                }

                if (!keys.Add(GameInfoValidation.Key(value!)))
                {
                    skipped.Add(new(index, "duplicate"));
                    continue;
                }

                additions.Add(new(type, value!, item.Source, item.Reference, item.Attribution));
            }

            if (additions.Count > 0)
                await gameInfoRepository.CreateRangeAsync(additions, ct);

            return new GameInfoImportResult(additions.Count, skipped);
        }, cancellationToken);
}
