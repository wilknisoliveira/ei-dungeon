namespace ei_back.Core.Application.Service.Auth;

internal static class SessionCredential
{
    // The prefix separates cookie credentials from legacy credentials that required an access JWT.
    internal const string Prefix = "v1.";
    private static readonly TimeSpan RotationGrace = TimeSpan.FromSeconds(30);

    internal static bool IsCookieToken(string? value) =>
        value != null && value.Length > Prefix.Length && value.Length <= 128 &&
        value.StartsWith(Prefix, StringComparison.Ordinal);

    internal static bool WasRecentlyRotated(DateTimeOffset lastRotation, DateTimeOffset now) =>
        now - lastRotation <= RotationGrace;
}
