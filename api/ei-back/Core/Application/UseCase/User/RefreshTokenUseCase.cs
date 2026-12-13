using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Auth;
using ei_back.Core.Application.Service.Auth.Interfaces;
using ei_back.Core.Application.Service.Encryption.Interfaces;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Application.UseCase.User.Interfaces;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;

namespace ei_back.Core.Application.UseCase.User;

public class RefreshTokenUseCase(IUserRepository userRepository, IRefreshTokenRepository refreshTokenRepository,
    IEncryptionService encryptionService, IApplicationSessionService sessionService, IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRefreshTokenUseCase
{
    public Task<TokenDtoReponse?> Handler(string? refreshToken, CancellationToken cancellationToken = default)
    {
        if (!SessionCredential.IsCookieToken(refreshToken))
            throw new UnauthorizedException("Invalid credentials.");

        var hash = encryptionService.ComputeSha256Hash(refreshToken!);
        return unitOfWork.ExecuteInTransactionAsync<TokenDtoReponse?>(async ct =>
        {
            var session = await refreshTokenRepository.LockByTokenHashAsync(hash, ct);
            var now = timeProvider.GetUtcNow();
            if (session == null || session.ExpiresAt <= now || session.AbsoluteExpiresAt <= now)
                throw new UnauthorizedException("Invalid credentials.");

            if (session.TokenHash != hash)
            {
                if (SessionCredential.WasRecentlyRotated(session.UpdatedAt, now))
                    return null; // The browser can retry using the cookie installed by the winner.

                throw new UnauthorizedException("Invalid credentials.");
            }

            var user = await userRepository.FindByIdAsync(session.UserId, ct);
            if (user?.EmailVerifiedAt == null)
                throw new UnauthorizedException("Invalid credentials.");

            return sessionService.Rotate(user, session, now);
        }, cancellationToken);
    }
}
