using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.Repository;

public interface IGameInfoRepository : IRepository<GameInfo>
{
    Task<IEnumerable<GameInfo>> GetLimitRandomValuesByType(int limit, InfoType type, CancellationToken cancellationToken);
    Task<(List<GameInfo> Items, int Total)> SearchAsync(InfoType? type, string? search, int offset, int pageSize,
        CancellationToken cancellationToken);
    Task<List<string>> GetValuesAsync(InfoType type, Guid? exceptId, CancellationToken cancellationToken);
    Task AcquireWriteLockAsync(CancellationToken cancellationToken);
    Task<int> DeleteSelectedAsync(Guid[] ids, CancellationToken cancellationToken);
}
