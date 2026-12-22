using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Context.Repository;

public sealed class BillingRepository(EIContext context) : IBillingRepository
{
    public async Task LockAsync(Guid userId, CancellationToken ct) =>
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({userId.ToString()}, 13))", ct);

    public Task<PremiumAccount?> AccountAsync(Guid userId, CancellationToken ct) =>
        context.Set<PremiumAccount>().SingleOrDefaultAsync(x => x.UserId == userId, ct);

    public Task<Guid?> OwnerAsync(string? customer, string? intent, CancellationToken ct) =>
        customer != null
            ? context.Set<PremiumAccount>().Where(x => x.CustomerId == customer).Select(x => (Guid?)x.UserId).SingleOrDefaultAsync(ct)
            : context.Set<PremiumPayment>().Where(x => x.PaymentIntentId == intent).Select(x => (Guid?)x.UserId).SingleOrDefaultAsync(ct);

    public Task<List<PremiumPayment>> PaymentsAsync(Guid userId, CancellationToken ct) =>
        context.Set<PremiumPayment>().Include(x => x.Grant).Where(x => x.UserId == userId)
            .OrderByDescending(x => x.PaidAt).ToListAsync(ct);

    public Task<bool> ReceivedAsync(string id, CancellationToken ct) =>
        context.Set<BillingReceipt>().AnyAsync(x => x.Id == id, ct);

    public void Add(PremiumAccount account) => context.Add(account);
    public void Add(PremiumPayment payment) => context.Add(payment);
    public void Record(string id) => context.Add(new BillingReceipt { Id = id });
}
