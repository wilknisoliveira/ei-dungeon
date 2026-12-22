using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Context.Repository;

public sealed class PremiumTicketRepository(EIContext context) : IPremiumTicketRepository
{
    public Task<PremiumPayment?> FindAsync(Guid userId, Guid periodId, CancellationToken cancellationToken) =>
        context.Set<PremiumPayment>().AsNoTracking().Include(x => x.Grant)
            .SingleOrDefaultAsync(x => x.UserId == userId && x.GrantId == periodId, cancellationToken);
}
