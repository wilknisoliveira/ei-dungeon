using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Encryption.Interfaces;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Domain.Entity;

namespace ei_back.Tests.Core.Application.UseCase.User;

public class LogoutUseCaseTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handler_CurrentOrRecentlyRotatedCookie_RevokesOnlyTheMatchingSession(bool current)
    {
        var refresh = A.Fake<IRefreshTokenRepository>();
        var encryption = A.Fake<IEncryptionService>();
        var unitOfWork = new TestUnitOfWork();
        var token = new RefreshToken
        {
            Id = Guid.NewGuid(), TokenHash = current ? "hash" : "winner",
            PreviousTokenHash = current ? null : "hash", UpdatedAt = DateTimeOffset.UtcNow
        };
        A.CallTo(() => encryption.ComputeSha256Hash("v1.refresh")).Returns("hash");
        A.CallTo(() => refresh.LockByTokenHashAsync("hash", CancellationToken.None)).Returns(token);

        await new LogoutUseCase(refresh, encryption, unitOfWork, TimeProvider.System).Handler("v1.refresh");

        A.CallTo(() => refresh.Delete(token.Id)).MustHaveHappenedOnceExactly();
        A.CallTo(() => refresh.DeleteByUserId(A<Guid>._)).MustNotHaveHappened();
        unitOfWork.Committed.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("legacy")]
    [InlineData("v1.already-revoked")]
    public async Task Handler_NoActiveSession_IsIdempotent(string? cookie)
    {
        var refresh = A.Fake<IRefreshTokenRepository>();
        var encryption = A.Fake<IEncryptionService>();
        await new LogoutUseCase(refresh, encryption, new TestUnitOfWork(), TimeProvider.System).Handler(cookie);

        A.CallTo(() => refresh.Delete(A<Guid>._)).MustNotHaveHappened();
        A.CallTo(() => refresh.DeleteByUserId(A<Guid>._)).MustNotHaveHappened();
    }
}
