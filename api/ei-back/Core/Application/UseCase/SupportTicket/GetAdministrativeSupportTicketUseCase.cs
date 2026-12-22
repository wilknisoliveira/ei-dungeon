using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.SupportTicket.Dtos;
using ei_back.Core.Application.UseCase.SupportTicket.Interfaces;

namespace ei_back.Core.Application.UseCase.SupportTicket;

public sealed class GetAdministrativeSupportTicketUseCase(ISupportTicketRepository repository,
    IPremiumTicketRepository? payments = null, TimeProvider? clock = null)
    : IGetAdministrativeSupportTicketUseCase
{
    public async Task<SupportTicketDetail> Handler(Guid ticketId, CancellationToken cancellationToken)
    {
        var ticket = await repository.GetAsync(ticketId, null, cancellationToken);
        var found = SupportTicketDetails.RequireFound(ticket);
        var review = await RefundReviews.GetAsync(found, payments, (clock ?? TimeProvider.System).GetUtcNow(), cancellationToken);
        return SupportTicketDetails.Map(found, includeOwner: true) with { Payment = review };
    }
}
