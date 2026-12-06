using ei_back.Core.Application.UseCase.User.Dtos;

namespace ei_back.UserInterface.Api;

internal static class RefreshSessionCookie
{
    private const string Name = "ei-refresh";
    private const string Path = "/api/user/auth";

    internal static string? Read(HttpRequest request) => request.Cookies[Name];

    internal static void Write(HttpContext context, IWebHostEnvironment environment, TokenDtoReponse session)
    {
        var options = Options(context.Request, environment);
        options.Expires = session.RefreshCookieExpiresAt;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Cookies.Append(Name, session.RefreshToken, options);
    }

    internal static void Clear(HttpContext context, IWebHostEnvironment environment)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Cookies.Delete(Name, Options(context.Request, environment));
    }

    private static CookieOptions Options(HttpRequest request, IWebHostEnvironment environment) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        IsEssential = true
    };
}
