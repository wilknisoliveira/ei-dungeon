using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Auth.Interfaces;
using ei_back.Core.Application.Service.Encryption.Interfaces;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;
using UserEntity = ei_back.Core.Domain.Entity.User;

namespace ei_back.Tests.Core.Application.UseCase.User;

public class RefreshTokenUseCaseTests
{
    private readonly IUserRepository users = A.Fake<IUserRepository>();
    private readonly IRefreshTokenRepository refresh = A.Fake<IRefreshTokenRepository>();
    private readonly IEncryptionService encryption = A.Fake<IEncryptionService>();
    private readonly IApplicationSessionService sessions = A.Fake<IApplicationSessionService>();
    private readonly TestUnitOfWork unitOfWork = new();
    private readonly TimeProvider clock = A.Fake<TimeProvider>();
    private readonly DateTimeOffset now = new(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

    public RefreshTokenUseCaseTests()
    {
        A.CallTo(() => clock.GetUtcNow()).Returns(now);
        A.CallTo(() => encryption.ComputeSha256Hash("v1.refresh")).Returns("hash");
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public async Task Handler_CookieToken_RefreshesOnlyActiveVerifiedSession(bool verified, bool idleExpired, bool absoluteExpired)
    {
        var user = new UserEntity("player@example.com", null, UserRole.CommonUser)
        {
            Id = Guid.NewGuid(), EmailVerifiedAt = verified ? now : null
        };
        var stored = new RefreshToken
        {
            Id = Guid.NewGuid(), UserId = user.Id, TokenHash = "hash",
            ExpiresAt = now.AddDays(idleExpired ? -1 : 1),
            AbsoluteExpiresAt = absoluteExpired ? now : null
        };
        A.CallTo(() => users.FindByIdAsync(user.Id, CancellationToken.None)).Returns(user);
        A.CallTo(() => refresh.LockByTokenHashAsync("hash", CancellationToken.None)).Returns(stored);
        var result = new TokenDtoReponse(true, "created", "expires", "new-access", "v1.new-refresh");
        A.CallTo(() => sessions.Rotate(user, stored, now)).Returns(result);
        var useCase = new RefreshTokenUseCase(users, refresh, encryption, sessions, unitOfWork, clock);

        if (verified && !idleExpired && !absoluteExpired)
        {
            (await useCase.Handler("v1.refresh")).Should().BeSameAs(result);
            unitOfWork.Committed.Should().BeTrue();
        }
        else
        {
            Func<Task> action = () => useCase.Handler("v1.refresh");
            await action.Should().ThrowAsync<UnauthorizedException>();
            A.CallTo(() => sessions.Rotate(A<UserEntity>._, A<RefreshToken>._, A<DateTimeOffset>._)).MustNotHaveHappened();
        }
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(31, false)]
    public async Task Handler_PreviousCookieToken_ReportsOnlyRecentRotationAsContention(int ageInSeconds, bool recent)
    {
        var stored = new RefreshToken
        {
            TokenHash = "new-hash", PreviousTokenHash = "hash",
            UpdatedAt = now.AddSeconds(-ageInSeconds), ExpiresAt = now.AddDays(1)
        };
        A.CallTo(() => refresh.LockByTokenHashAsync("hash", CancellationToken.None)).Returns(stored);
        var useCase = new RefreshTokenUseCase(users, refresh, encryption, sessions, unitOfWork, clock);

        if (recent)
            (await useCase.Handler("v1.refresh")).Should().BeNull();
        else
            await FluentActions.Awaiting(() => useCase.Handler("v1.refresh")).Should().ThrowAsync<UnauthorizedException>();

        A.CallTo(() => sessions.Rotate(A<UserEntity>._, A<RefreshToken>._, A<DateTimeOffset>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("legacy")]
    [InlineData("v1.revoked")]
    public async Task Handler_NoActiveSession_RejectsCookie(string? cookie)
    {
        var useCase = new RefreshTokenUseCase(users, refresh, encryption, sessions, unitOfWork, clock);

        await FluentActions.Awaiting(() => useCase.Handler(cookie)).Should().ThrowAsync<UnauthorizedException>();
    }
}
