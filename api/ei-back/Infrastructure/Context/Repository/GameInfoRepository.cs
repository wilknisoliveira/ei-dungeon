using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Context.Repository;

public class GameInfoRepository : GenericRepository<GameInfo>, IGameInfoRepository
{
    public GameInfoRepository(EIContext context) : base(context) { }

    public async Task<IEnumerable<GameInfo>> GetLimitRandomValuesByType(int limit, InfoType type,
        CancellationToken cancellationToken)
    {
        var query = _context.GameInfos.AsNoTracking().Where(entry => entry.Type == type);
        if (type == InfoType.CharacterName)
            query = query.Where(entry => entry.Value.Trim().Length >= 4 && entry.Value.Trim().Length <= 50);

        return await query.Where(entry => entry.Value.Trim() != "")
            .OrderBy(entry => EF.Functions.Random()).Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<(List<GameInfo> Items, int Total)> SearchAsync(InfoType? type, string? search, int offset,
        int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.GameInfos.AsNoTracking()
            .Where(entry => CharacterCatalogTypes.Active.Contains(entry.Type));
        if (type.HasValue)
            query = query.Where(entry => entry.Type == type.Value);

        if (!string.IsNullOrEmpty(search))
        {
            var escaped = search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            query = query.Where(entry => EF.Functions.ILike(entry.Value, $"%{escaped}%", "\\"));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(entry => entry.Type).ThenBy(entry => entry.Value).ThenBy(entry => entry.Id)
            .Skip(offset).Take(pageSize).ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<List<string>> GetValuesAsync(InfoType type, Guid? exceptId, CancellationToken cancellationToken) =>
        _context.GameInfos.Where(entry => entry.Type == type && (!exceptId.HasValue || entry.Id != exceptId.Value))
            .Select(entry => entry.Value).ToListAsync(cancellationToken);

    public Task AcquireWriteLockAsync(CancellationToken cancellationToken) =>
        _context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1179473264, 2)", cancellationToken);

    public Task<int> DeleteSelectedAsync(Guid[] ids, CancellationToken cancellationToken) =>
        _context.GameInfos.Where(entry => ids.Contains(entry.Id)).ExecuteDeleteAsync(cancellationToken);
}
