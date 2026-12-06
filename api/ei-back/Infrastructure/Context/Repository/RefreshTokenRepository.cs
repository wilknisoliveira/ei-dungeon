using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Context.Repository
{
    public class RefreshTokenRepository : GenericRepository<RefreshToken>, IRefreshTokenRepository
    {
        public RefreshTokenRepository(EIContext context) : base(context) { }

        public async Task<RefreshToken?> LockByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        {
            if (_context.Database.CurrentTransaction == null)
                throw new InvalidOperationException("A refresh session lock requires an active transaction.");

            // Keep the same row through rotation. Postgres rechecks both hashes after waiting for the row lock.
            var sessions = await _context.Set<RefreshToken>()
                .FromSql($"""
                    SELECT * FROM refresh_tokens
                    WHERE token_hash = {tokenHash} OR previous_token_hash = {tokenHash}
                    FOR UPDATE
                    """)
                .ToListAsync(cancellationToken);
            return sessions.SingleOrDefault();
        }

        public async Task<List<RefreshToken>> FindAllByUserId(Guid userId, CancellationToken cancellationToken = default)
        {
            return await _context.Set<RefreshToken>()
                .Where(x => x.UserId == userId)
                .ToListAsync(cancellationToken);
        }

        public void DeleteByUserId(Guid userId)
        {
            var tokens = _context.Set<RefreshToken>()
                .Where(x => x.UserId == userId)
                .ToList();

            _context.Set<RefreshToken>().RemoveRange(tokens);
        }
    }
}
