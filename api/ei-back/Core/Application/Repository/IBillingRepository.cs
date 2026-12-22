using ei_back.Core.Domain.Entity;

namespace ei_back.Core.Application.Repository;

public interface IBillingRepository
{
    Task LockAsync(Guid userId, CancellationToken ct);
    Task<PremiumAccount?> AccountAsync(Guid userId, CancellationToken ct);
    Task<Guid?> OwnerAsync(string? customer, string? intent, CancellationToken ct);
    Task<List<PremiumPayment>> PaymentsAsync(Guid userId, CancellationToken ct);
    Task<bool> ReceivedAsync(string id, CancellationToken ct);
    void Add(PremiumAccount account);
    void Add(PremiumPayment payment);
    void Record(string id);
}
