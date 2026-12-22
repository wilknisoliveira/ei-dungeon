using ei_back.Core.Domain.Entity;

namespace ei_back.Core.Application.Repository;

public interface IPremiumTicketRepository
{
    Task<PremiumPayment?> FindAsync(Guid userId, Guid periodId, CancellationToken cancellationToken);
}
