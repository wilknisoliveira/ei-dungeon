using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using ei_back.Infrastructure.Context;
using ei_back.Infrastructure.Context.Repository;
using Microsoft.EntityFrameworkCore;
using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Auth;
using ei_back.Core.Application.Service.Encryption;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;
using ei_back.Infrastructure.Token;
namespace ei_back.Tests.Infrastructure;

public class ApplicationSessionTests
{
    private static TokenConfiguration Configuration() => new()
    {
        Secret = new string('s', 64), Issuer = "test", Audience = "test", Minutes = 15, DaysToExpiry = 7
    };

    [Fact]
    public void Session_EmitsInternalSubjectAndStoresOnlyRefreshHash()
    {
        var refresh = A.Fake<IRefreshTokenRepository>();
        var user = new User("player@example.com", null, UserRole.CommonUser) { Id = Guid.NewGuid() };
        var config = Configuration();
        var tokens = new TokenService(config);
        var encryption = new EncryptionService();
        var session = new ApplicationSessionService(tokens, refresh, encryption, config).Create(user);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(session.AccessToken);
        jwt.Subject.Should().Be(user.Id.ToString());
        jwt.Claims.Should().NotContain(x => x.Type == "unique_name" || x.Type == "fullName");
        A.CallTo(() => refresh.Create(A<RefreshToken>.That.Matches(x => x.UserId == user.Id && x.TokenHash == encryption.ComputeSha256Hash(session.RefreshToken))))
            .MustHaveHappenedOnceExactly();
        new GetUserIdUseCase().Handler(tokens.GetPrincipalFromExpiredToken(session.AccessToken)).Should().Be(user.Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Session_RotatingNearPersistentDeadline_PreservesModeAndLimitsCookie(bool rememberMe)
    {
        var now = new DateTimeOffset(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);
        var clock = A.Fake<TimeProvider>();
        A.CallTo(() => clock.GetUtcNow()).Returns(now);
        var refresh = A.Fake<IRefreshTokenRepository>();
        RefreshToken? stored = null;
        A.CallTo(() => refresh.Create(A<RefreshToken>._)).Invokes((RefreshToken value) => stored = value);
        var config = Configuration();
        var service = new ApplicationSessionService(new TokenService(config), refresh, new EncryptionService(), config, clock);
        var user = new User("player@example.com", null, UserRole.CommonUser) { Id = Guid.NewGuid() };

        var signIn = service.Create(user, rememberMe);
        signIn.RefreshCookieExpiresAt.Should().Be(rememberMe ? now.AddDays(7) : null);
        var previousHash = stored!.TokenHash;
        var refreshed = service.Rotate(user, stored, now.AddDays(27));

        refreshed.RefreshToken.Should().NotBe(signIn.RefreshToken);
        stored.PreviousTokenHash.Should().Be(previousHash);
        stored.AbsoluteExpiresAt.Should().Be(rememberMe ? now.AddDays(30) : null);
        stored.ExpiresAt.Should().Be(now.AddDays(rememberMe ? 30 : 34));
        refreshed.RefreshCookieExpiresAt.Should().Be(rememberMe ? now.AddDays(30) : null);
        JsonSerializer.Serialize(refreshed).Should().NotContain(refreshed.RefreshToken);
    }

    [VerificationDatabaseFact]
    public async Task ConcurrentRefresh_OneRotationWinsAndLogoutRevokesTheWinner()
    {
        var config = Configuration();
        var encryption = new EncryptionService();
        var tokens = new TokenService(config);
        var clock = TimeProvider.System;
        var userId = Guid.NewGuid();
        string original;
        await using (var db = VerificationTestSupport.Open())
        {
            var now = clock.GetUtcNow();
            var email = userId.ToString("N") + "@example.com";
            var user = new User(email, null, UserRole.CommonUser)
            {
                Id = userId, NormalizedEmail = email.ToUpperInvariant(), EmailVerifiedAt = now,
                CreatedAt = now, UpdatedAt = now
            };
            db.Users.Add(user);
            var sessions = new ApplicationSessionService(tokens, new RefreshTokenRepository(db), encryption, config, clock);
            original = sessions.Create(user, true).RefreshToken;
            await db.SaveChangesAsync();
        }

        async Task<TokenDtoReponse?> Refresh(string credential)
        {
            await using var db = VerificationTestSupport.Open();
            var refresh = new RefreshTokenRepository(db);
            var sessions = new ApplicationSessionService(tokens, refresh, encryption, config, clock);
            return await new RefreshTokenUseCase(new UserRepository(db), refresh, encryption, sessions, new UnitOfWork(db), clock)
                .Handler(credential);
        }

        var results = await Task.WhenAll(Refresh(original), Refresh(original));
        results.Count(x => x == null).Should().Be(1);
        var winner = results.OfType<TokenDtoReponse>().Single();
        await using (var db = VerificationTestSupport.Open())
        {
            (await db.RefreshTokens.CountAsync(session => session.UserId == userId)).Should().Be(1);
            await new LogoutUseCase(new RefreshTokenRepository(db), encryption, new UnitOfWork(db), clock).Handler(original);
        }

        await FluentActions.Awaiting(() => Refresh(winner.RefreshToken)).Should().ThrowAsync<UnauthorizedException>();
        await using var cleanup = VerificationTestSupport.Open();
        await cleanup.Users.Where(user => user.Id == userId).ExecuteDeleteAsync();
    }

    [Fact]
    public void RefreshTokenValidation_RejectsWrongAudienceAndMalformedTokensAsUnauthorized()
    {
        var expected = new TokenService(Configuration());
        var otherConfig = Configuration();
        otherConfig.Audience = "another-app";
        var foreign = new TokenService(otherConfig).GenerateAccessToken(Array.Empty<System.Security.Claims.Claim>());
        Action foreignToken = () => expected.GetPrincipalFromExpiredToken(foreign);
        foreignToken.Should().Throw<UnauthorizedException>();
        Action malformed = () => expected.GetPrincipalFromExpiredToken("malformed-token");
        malformed.Should().Throw<UnauthorizedException>();
    }
}
