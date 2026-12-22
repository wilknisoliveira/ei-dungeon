using ei_back.Core.Application.Service.Email.Interfaces;
using ei_back.Core.Application.Service.Email.Templates;
using ei_back.Core.Domain.Entity;
using Microsoft.Extensions.Options;

namespace ei_back.Core.Application.Service.Email;

public sealed class SubscriptionNotificationService(IEmailSender sender,
    IOptions<AdministrativeNotificationOptions> options)
{
    public async Task SendAsync(SubscriptionNotice notice, string? playerEmail, CancellationToken cancellationToken)
    {
        var administrators = options.Value.AdministrativeRecipients;
        var adminNotice = notice.Kind is "Dispute" or "Fraud";
        if (adminNotice ? administrators.Length == 0 : string.IsNullOrWhiteSpace(playerEmail))
            return;

        var locale = !adminNotice && notice.Locale is "pt-BR" or "es" ? notice.Locale : "en";
        var (title, body) = Copy(notice.Kind, locale);
        var action = locale switch
        {
            "pt-BR" => "Abrir EI Dungeon",
            "es" => "Abrir EI Dungeon",
            _ => "Open EI Dungeon"
        };
        var url = $"{options.Value.WebOrigin}/{locale}/" + (adminNotice ? "admin?section=support-tickets" : "settings");
        var html = NotificationEmailTemplate.Render(locale, title, body, [], (action, url));
        var email = new OutgoingEmail(adminNotice ? administrators[0] : playerEmail!, $"EI Dungeon — {title}",
            $"{title}\n\n{body}\n\n{action} {url}", html)
        {
            BlindCopyRecipients = adminNotice ? administrators[1..] : [],
            IdempotencyKey = $"premium-{notice.Key}"
        };
        await sender.SendAsync(email, cancellationToken);
    }

    private static (string Title, string Body) Copy(string kind, string locale) => (kind, locale) switch
    {
        ("Welcome", "pt-BR") => ("Premium ativado", "Sua assinatura está ativa. Você recebeu 750 Sparks para este mês."),
        ("Welcome", "es") => ("Premium activado", "Tu suscripción está activa. Recibiste 750 Sparks para este mes."),
        ("Welcome", _) => ("Premium activated", "Your subscription is active. You received 750 Sparks for this month."),
        ("Recovered", "pt-BR") => ("Pagamento recuperado", "Seu novo mês Premium começou com 750 Sparks."),
        ("Recovered", "es") => ("Pago recuperado", "Tu nuevo mes Premium comenzó con 750 Sparks."),
        ("Recovered", _) => ("Payment recovered", "Your new Premium month has started with 750 Sparks."),
        ("Canceling", "pt-BR") => ("Cancelamento programado", "Seus benefícios continuam até o fim do período pago. Você pode manter a assinatura pelas configurações."),
        ("Canceling", "es") => ("Cancelación programada", "Tus beneficios continúan hasta el final del período pagado. Puedes mantener la suscripción en ajustes."),
        ("Canceling", _) => ("Cancellation scheduled", "Your benefits continue until the paid period ends. You can keep your subscription from Settings."),
        ("Reversal", "pt-BR") => ("Assinatura mantida", "Sua assinatura Premium voltará a renovar automaticamente."),
        ("Reversal", "es") => ("Suscripción mantenida", "Tu suscripción Premium volverá a renovarse automáticamente."),
        ("Reversal", _) => ("Subscription kept", "Your Premium subscription will renew automatically again."),
        ("Ended", "pt-BR") => ("Assinatura encerrada", "Você pode continuar suas aventuras com os Sparks gratuitos disponíveis."),
        ("Ended", "es") => ("Suscripción finalizada", "Puedes continuar tus aventuras con los Sparks gratuitos disponibles."),
        ("Ended", _) => ("Subscription ended", "You can continue your adventures with available Free Sparks."),
        ("Dispute", _) => ("Payment dispute opened", "Premium benefits for the affected payment were suspended. Review the dispute in Stripe Dashboard."),
        ("Fraud", _) => ("Payment flagged for review", "Review the payment in Stripe Dashboard."),
        (_, "pt-BR") => ("Renovação Premium pendente", "Você pode jogar com Sparks gratuitos enquanto regulariza o pagamento nas configurações."),
        (_, "es") => ("Renovación Premium pendiente", "Puedes jugar con Sparks gratuitos mientras regularizas el pago en ajustes."),
        _ => ("Premium renewal pending", "You can play with Free Sparks while you update your payment in Settings.")
    };
}
