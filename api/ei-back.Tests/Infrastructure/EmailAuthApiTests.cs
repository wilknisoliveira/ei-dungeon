using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ei_back.Core.Application.UseCase.User;
using ei_back.Core.Application.UseCase.User.Interfaces;
using ei_back.Core.Application.UseCase.User.Dtos;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Core.Application.Repository;
using ei_back.Infrastructure.Exceptions;
using ei_back.Infrastructure.Extensions;
using ei_back.UserInterface.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ei_back.Tests.Infrastructure;

public class EmailAuthApiTests
{
    [Fact]
    public async Task ActualMvcContracts_ValidatePayloadsAndReturnEmptySuccessesAndStableErrors()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.Services.AddLocalization();
        builder.Services.AddCors();
        builder.Services.AddControllers().AddApplicationPart(typeof(AuthController).Assembly);
        builder.Services.AddRateLimitingPolicies();
        builder.Services.AddExceptionHandler<AppExceptionHandler>();
        builder.Services.AddSingleton(A.Fake<IRequestEmailVerificationUseCase>());
        builder.Services.AddSingleton(A.Fake<IRequestPasswordRecoveryUseCase>());
        var confirmation = A.Fake<IConfirmEmailVerificationUseCase>();
        A.CallTo(() => confirmation.Handler(A<ei_back.Core.Application.UseCase.User.Dtos.ConfirmEmailVerificationRequestDto>._, A<CancellationToken>._))
            .Returns(CodeConfirmationResult.Confirmed);
        builder.Services.AddSingleton(confirmation);
        var recovery = A.Fake<IConfirmPasswordRecoveryUseCase>();
        A.CallTo(() => recovery.Handler(A<ei_back.Core.Application.UseCase.User.Dtos.ConfirmPasswordRecoveryRequestDto>._, A<CancellationToken>._))
            .Returns(CodeConfirmationResult.Invalid);
        builder.Services.AddSingleton(recovery);
        var signin = A.Fake<ISignInUseCase>();
        A.CallTo(() => signin.Handler(A<ei_back.Core.Application.UseCase.User.Dtos.LoginDtoRequest>._, A<CancellationToken>._))
            .Throws(new EmailVerificationRequiredException());
        builder.Services.AddSingleton(signin);
        var refresh = A.Fake<IRefreshTokenUseCase>();
        builder.Services.AddSingleton(refresh);
        var logout = A.Fake<ILogoutUseCase>();
        builder.Services.AddSingleton(logout);
        builder.Services.AddSingleton(A.Fake<IChangePasswordUseCase>());
        builder.Services.AddSingleton(A.Fake<IGetUserIdUseCase>());
        builder.Services.AddSingleton(A.Fake<IUnitOfWork>());
        await using var app = builder.Build();
        app.UseExceptionHandler(_ => { });
        app.UseRouting();
        app.UseRateLimiter();
        app.MapControllers();
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        foreach (var route in new[] { "email-verification", "password-recovery" })
        {
            var result = await client.PostAsJsonAsync("/api/user/auth/" + route, new { email = "test@example.com" });
            result.StatusCode.Should().Be(HttpStatusCode.Accepted);
            (await result.Content.ReadAsStringAsync()).Should().BeEmpty();
        }
        var confirmed = await client.PostAsJsonAsync("/api/user/auth/email-verification/confirm", new { email = "test@example.com", code = "000123" });
        confirmed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await confirmed.Content.ReadAsStringAsync()).Should().BeEmpty();
        var invalid = await client.PostAsJsonAsync("/api/user/auth/password-recovery/confirm", new { email = "test@example.com", code = "000123", newPassword = "new-password" });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());
        error.RootElement.GetProperty("code").GetString().Should().Be("invalid_verification_code");
        error.RootElement.GetProperty("statusCode").GetInt32().Should().Be(400);
        var badPayload = await client.PostAsJsonAsync("/api/user/auth/password-recovery/confirm", new { email = "test@example.com", code = "12345x", newPassword = "a" });
        badPayload.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        JsonDocument.Parse(await badPayload.Content.ReadAsStringAsync()).RootElement.GetProperty("errors").ValueKind.Should().Be(JsonValueKind.Object);
        (await client.PostAsync("/api/user/auth/refresh", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        A.CallTo(() => refresh.Handler(A<string?>._, A<CancellationToken>._)).MustNotHaveHappened();
        client.DefaultRequestHeaders.Add("Origin", client.BaseAddress.GetLeftPart(UriPartial.Authority));
        var login = await client.PostAsJsonAsync("/api/user/auth/signin", new { email = "tester@example.com", password = "password" });
        login.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        JsonDocument.Parse(await login.Content.ReadAsStringAsync()).RootElement.GetProperty("code").GetString().Should().Be("email_verification_required");

        var deadline = DateTimeOffset.UtcNow.AddDays(7);
        A.CallTo(() => signin.Handler(A<LoginDtoRequest>.That.Matches(value => value.RememberMe), A<CancellationToken>._))
            .Returns(new TokenDtoReponse(true, "created", "expires", "access", "v1.old-refresh", deadline));
        A.CallTo(() => signin.Handler(A<LoginDtoRequest>.That.Matches(value => !value.RememberMe), A<CancellationToken>._))
            .Returns(new TokenDtoReponse(true, "created", "expires", "access", "v1.old-refresh"));
        foreach (var rememberMe in new[] { false, true })
        {
            var result = await client.PostAsJsonAsync("/api/user/auth/signin", new
            {
                email = "tester@example.com", password = "password", rememberMe
            });
            result.StatusCode.Should().Be(HttpStatusCode.OK);
            var cookie = result.Headers.GetValues("Set-Cookie").Single();
            cookie.Should().Contain("ei-refresh=v1.old-refresh").And.Contain("httponly")
                .And.Contain("samesite=strict").And.Contain("secure").And.Contain("path=/api/user/auth");
            cookie.Contains("expires=", StringComparison.Ordinal).Should().Be(rememberMe);
            var response = JsonDocument.Parse(await result.Content.ReadAsStringAsync()).RootElement;
            response.GetProperty("accessToken").GetString().Should().Be("access");
            response.TryGetProperty("refreshToken", out _).Should().BeFalse();
        }

        A.CallTo(() => refresh.Handler("v1.old-refresh", A<CancellationToken>._))
            .Returns(new TokenDtoReponse(true, "created", "expires", "next-access", "v1.fresh-refresh", deadline));
        client.DefaultRequestHeaders.Add("Cookie", "ei-refresh=v1.old-refresh");
        var renewed = await client.PostAsync("/api/user/auth/refresh", null);
        renewed.StatusCode.Should().Be(HttpStatusCode.OK);
        renewed.Headers.GetValues("Set-Cookie").Single().Should().Contain("ei-refresh=v1.fresh-refresh");
        (await renewed.Content.ReadAsStringAsync()).Should().NotContain("v1.fresh-refresh");
        A.CallTo(() => refresh.Handler("v1.old-refresh", A<CancellationToken>._)).Returns((TokenDtoReponse?)null);
        var conflict = await client.PostAsync("/api/user/auth/refresh", null);
        conflict.StatusCode.Should().Be(HttpStatusCode.Conflict);
        conflict.Headers.Contains("Set-Cookie").Should().BeFalse();

        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "https://untrusted.example");
        var forbiddenLogout = await client.PostAsync("/api/user/auth/logout", null);
        forbiddenLogout.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        forbiddenLogout.Headers.Contains("Set-Cookie").Should().BeFalse();
        A.CallTo(() => logout.Handler(A<string?>._, A<CancellationToken>._)).MustNotHaveHappened();
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", client.BaseAddress.GetLeftPart(UriPartial.Authority));
        var revoked = await client.PostAsync("/api/user/auth/logout", null);
        revoked.StatusCode.Should().Be(HttpStatusCode.NoContent);
        revoked.Headers.GetValues("Set-Cookie").Single().Should().Contain("ei-refresh=;").And.Contain("path=/api/user/auth");
        A.CallTo(() => logout.Handler("v1.old-refresh", A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        await app.StopAsync();
    }
}