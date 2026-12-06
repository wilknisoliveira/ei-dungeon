using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Auth;
using ei_back.Core.Application.Service.Encryption.Interfaces;
using ei_back.Core.Application.UseCase.User.Interfaces;

namespace ei_back.Core.Application.UseCase.User;

public class LogoutUseCase(IRefreshTokenRepository refreshTokenRepository, IEncryptionService encryptionService,
    IUnitOfWork unitOfWork, TimeProvider timeProvider) : ILogoutUseCase
{
    public async Task Handler(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (!SessionCredential.IsCookieToken(refreshToken))
            return;

        var hash = encryptionService.ComputeSha256Hash(refreshToken!);
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var session = await refreshTokenRepository.LockByTokenHashAsync(hash, ct);
            if (session != null && (session.TokenHash == hash ||
                SessionCredential.WasRecentlyRotated(session.UpdatedAt, timeProvider.GetUtcNow())))
            {
                refreshTokenRepository.Delete(session.Id);
            }

            return true;
        }, cancellationToken);
    }
}
