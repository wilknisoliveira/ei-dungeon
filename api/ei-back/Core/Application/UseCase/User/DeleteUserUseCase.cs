using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Subscription;
using ei_back.Core.Application.UseCase.User.Interfaces;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.User;

public sealed class DeleteUserUseCase(IUserRepository users, IBillingRepository billing, IBillingProvider provider,
    ISparkRepository sparks, ISubscriptionNotifications notices, IUnitOfWork unit) : IDeleteUserUseCase
{
    public Task Handler(Guid userId, CancellationToken cancellationToken = default) =>
        unit.ExecuteInTransactionAsync(async ct =>
        {
            await billing.LockAsync(userId, ct);
            _ = await users.FindByIdAsync(userId, ct)
                ?? throw new NotFoundException($"No user with id '{userId}' found.");

            var account = await billing.AccountAsync(userId, ct);
            if (account != null)
            {
                await provider.CloseAccountAsync(account.CustomerId, ct);

                await sparks.AcquireLockAsync(ct);
                foreach (var payment in await billing.PaymentsAsync(userId, ct))
                    payment.Grant.Revoke();

                await notices.CancelRemindersAsync(userId, ct);
                account.State = "Deleted";
                account.SessionId = null;
                account.FailedAt = null;
            }

            users.Delete(userId);
            return true;
        }, cancellationToken);
}
