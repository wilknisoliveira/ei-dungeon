using ei_back.Core.Domain.DomainExceptions;

namespace ei_back.Core.Application.Utils;

public static class RegistrationTerms
{
    public const string CurrentVersion = "2026-12-06-beta";

    public static string ValidateVersion(string? acceptedVersion)
    {
        if (string.IsNullOrWhiteSpace(acceptedVersion))
            throw new TermsAcceptanceException("terms_acceptance_required", "Accept the Terms of Use to create an account.");
        if (!string.Equals(acceptedVersion, CurrentVersion, StringComparison.Ordinal))
            throw new TermsAcceptanceException("terms_version_outdated", "Review and accept the current Terms of Use.");
        return CurrentVersion;
    }
}
