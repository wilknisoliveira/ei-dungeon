namespace ei_back.Core.Domain.DomainExceptions;

public sealed class TermsAcceptanceException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
