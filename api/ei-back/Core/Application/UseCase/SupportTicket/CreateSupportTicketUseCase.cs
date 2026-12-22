using System.Globalization;
using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Email.Interfaces;
using ei_back.Core.Application.UseCase.SupportTicket.Dtos;
using ei_back.Core.Application.UseCase.SupportTicket.Interfaces;
using ei_back.Core.Domain.DomainExceptions;
using Ticket = ei_back.Core.Domain.Entity.SupportTicket;

namespace ei_back.Core.Application.UseCase.SupportTicket;

public sealed class CreateSupportTicketUseCase(ISupportTicketRepository repository, IUserRepository users,
    IUnitOfWork unitOfWork, ISupportTicketNotificationService notifications, TimeProvider clock, IPremiumTicketRepository? payments = null, ISparkRepository? sparks = null) : ICreateSupportTicketUseCase
{
    public async Task<SupportTicketDetail> Handler(Guid ownerId, CreateSupportTicketRequest request,
        CancellationToken cancellationToken)
    {
        var type = request.Type ?? throw new SupportTicketException("support_ticket_invalid", "A conversation type is required.");
        var owner = await users.GetUserAndRolesAsync(ownerId, cancellationToken)
            ?? throw new SupportTicketException("support_ticket_not_found", "Account not found.");

        var locale = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "pt" => "pt-BR",
            "es" => "es",
            _ => "en"
        };

        var ticket = new Ticket(ownerId, request.Subject, type, request.Message, locale, clock.GetUtcNow());
        if (type == ei_back.Core.Domain.Enums.SupportTicketType.Payments && request.PeriodId is { } periodId)
        {
            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                if (sparks is not null)
                    await sparks.AcquireLockAsync(ct);
                if (payments is null || await payments.FindAsync(ownerId, periodId, ct) is not { } payment)
                    throw new SupportTicketException("support_ticket_invalid", "The selected payment is unavailable.");
                ticket.AttachPayment(periodId, payment.Grant.Consumed);
                repository.Add(ticket);
                return ticket.Id;
            }, cancellationToken);
        }
        else
        {
            repository.Add(ticket);
            await unitOfWork.CommitAsync(cancellationToken);
        }
        await notifications.NotifyTeamAsync(new(ticket.Id, ticket.Subject, ticket.Type, owner.Email, true, ticket.UpdatedAt),
            cancellationToken);

        return SupportTicketDetails.Map(ticket);
    }
}
