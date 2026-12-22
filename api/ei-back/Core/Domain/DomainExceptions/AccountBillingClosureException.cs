namespace ei_back.Core.Domain.DomainExceptions;

public sealed class AccountBillingClosureException()
    : Exception("We could not confirm billing cancellation. The account has been kept. Please try again.");
