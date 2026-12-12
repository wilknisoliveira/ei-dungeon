using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Auth.Interfaces;
using ei_back.Core.Application.Service.Encryption.Interfaces;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Domain.Entity;
using ei_back.Infrastructure.Extensions;
using ei_back.Infrastructure.Token;

namespace ei_back.Core.Application.Service.Auth;

public class ApplicationSessionService(ITokenService tokenService, IRefreshTokenRepository refreshTokenRepository,
    IEncryptionService encryptionService, TokenConfiguration tokenConfiguration, TimeProvider? timeProvider = null)
    : IApplicationSessionService
{
    public TokenDtoReponse Create(User user, bool rememberMe = false)
    {
        var now = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var session = new RefreshToken
        {
            UserId = user.Id,
            CreatedAt = now,
            AbsoluteExpiresAt = rememberMe ? now.AddDays(tokenConfiguration.RememberMeMaxDays) : null
        };
        var result = Issue(user, session, now);
        refreshTokenRepository.Create(session);
        return result;
    }

    public TokenDtoReponse Rotate(User user, RefreshToken session, DateTimeOffset now)
    {
        session.PreviousTokenHash = session.TokenHash;
        return Issue(user, session, now);
    }

    private TokenDtoReponse Issue(User user, RefreshToken session, DateTimeOffset now)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("email", user.Email),
            new("role", user.Role.GetEnumDescription())
        };
        var refreshToken = SessionCredential.Prefix + tokenService.GenerateRefreshToken();
        session.TokenHash = encryptionService.ComputeSha256Hash(refreshToken);
        session.UpdatedAt = now;
        var idleExpiry = now.AddDays(tokenConfiguration.DaysToExpiry);
        session.ExpiresAt = session.AbsoluteExpiresAt is { } deadline && deadline < idleExpiry ? deadline : idleExpiry;

        return new TokenDtoReponse(true, now.ToString("yyyy-MM-dd HH:mm:ss"),
            now.AddMinutes(tokenConfiguration.Minutes).ToString("yyyy-MM-dd HH:mm:ss"),
            tokenService.GenerateAccessToken(claims), refreshToken,
            session.AbsoluteExpiresAt == null ? null : session.ExpiresAt);
    }
}
