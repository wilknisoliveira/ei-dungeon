using ei_back.Core.Application.Repository;
using ei_back.Core.Application.UseCase.SupportTicket.Dtos;
using Ticket = ei_back.Core.Domain.Entity.SupportTicket;

namespace ei_back.Core.Application.UseCase.SupportTicket;

internal static class RefundReviews
{
    public static bool WithinWindow(DateTimeOffset paidAt, DateTimeOffset requestedAt)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var paidDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(paidAt, zone).DateTime);
        var requestedDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(requestedAt, zone).DateTime);
        return requestedAt >= paidAt && requestedDate <= paidDate.AddDays(7);
    }

    public static async Task<RefundReview?> GetAsync(Ticket ticket, IPremiumTicketRepository? payments,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (payments is null || ticket.PeriodId is not { } id
            || await payments.FindAsync(ticket.OwnerId, id, cancellationToken) is not { } payment)
            return null;

        return new(id, payment.PaidAt, ticket.CreatedAt, ticket.UsedAtRequest, payment.Grant.Consumed,
            payment.IsFirstPurchase, WithinWindow(payment.PaidAt, ticket.CreatedAt), payment.Grant.HasReservation(now),
            payment.Disputed, payment.Refunded, ticket.UsedAtReview, ticket.ReviewedAt);
    }
}
