using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Notifications;

public class EmailOutboxService
{
    private readonly IEmailOutboxRepository _outbox;
    private readonly IEmailSender _sender;

    public EmailOutboxService(IEmailOutboxRepository outbox, IEmailSender sender)
    {
        _outbox = outbox;
        _sender = sender;
    }

    public async Task<int> TraiterEnAttenteAsync(int limite = 50, CancellationToken ct = default)
    {
        var emails = await _outbox.ListerAEnvoyerAsync(limite, ct);
        var envoyes = 0;

        foreach (var email in emails)
        {
            if (email.Statut == StatutEnvoi.Echec)
            {
                if (email.Tentatives >= 3)
                    continue;

                email.Reessayer();
            }

            try
            {
                await _sender.EnvoyerAsync(email.Destinataire, email.Sujet, email.Corps, ct);
                email.MarquerEnvoye();
                envoyes++;
            }
            catch
            {
                email.MarquerEchec();
            }

            await _outbox.MettreAJourAsync(email, ct);
        }

        return envoyes;
    }
}
