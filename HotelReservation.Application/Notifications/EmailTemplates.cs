using System.Globalization;
using System.Net;

namespace HotelReservation.Application.Notifications;

public static class EmailTemplates
{
    public static string ReservationEnAttente(string prenom, string reference, DateTime arrivee,
        DateTime depart, string chambre, decimal montant)
        => Layout(prenom, "Votre demande est enregistrée", "Nous avons bien reçu votre demande de réservation. Elle sera confirmée par notre équipe.", reference,
            ("Arrivée", arrivee.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
            ("Départ", depart.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
            ("Chambre", chambre),
            ("Montant estimé", $"{montant.ToString("N2", CultureInfo.GetCultureInfo("fr-FR"))} MAD"));

    public static string ReservationConfirmee(string prenom, string reference, string jeton)
        => Layout(prenom, "Votre séjour est confirmé", "Votre réservation est confirmée. Présentez le code de vérification ci-dessous à la réception.", reference,
            ("Statut", "Confirmée"), ("QR_CODE", jeton));

    public static string ReservationAnnulee(string prenom, string reference)
        => Layout(prenom, "Votre réservation a été annulée", "La réservation indiquée ci-dessous a été annulée. Contactez notre réception si vous pensez qu’il s’agit d’une erreur.", reference,
            ("Statut", "Annulée"));

    private static string Layout(string prenom, string titre, string introduction, string reference,
        params (string Label, string Value)[] details)
    {
        var rows = string.Join("", details.Select(detail =>
        {
            var label = detail.Label == "QR_CODE" ? "Code de vérification" : Encode(detail.Label);
            var value = detail.Label == "QR_CODE"
                ? $"<div style=\"text-align:center;padding:10px 0;\"><img src=\"cid:stayflow-reservation-qr\" data-qr-token=\"{Encode(detail.Value)}\" width=\"180\" height=\"180\" alt=\"QR code de vérification\" style=\"display:block;width:180px;height:180px;margin:0 auto 8px;border:8px solid #ffffff;\"><span style=\"font-weight:400;color:#718078;\">À présenter à la réception</span></div>"
                : Encode(detail.Value);
            return $"<tr><td style=\"padding:11px 14px;color:#718078;border-bottom:1px solid #e8eee8;\">{label}</td><td style=\"padding:11px 14px;text-align:right;font-weight:600;color:#263a32;border-bottom:1px solid #e8eee8;word-break:break-word;\">{value}</td></tr>";
        }));

        return $"""<!doctype html><html lang="fr"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head><body style="margin:0;padding:24px 12px;background:#f4f6f2;font-family:Arial,Helvetica,sans-serif;color:#263a32;"><table role="presentation" cellpadding="0" cellspacing="0" width="100%" style="max-width:600px;margin:0 auto;background:#ffffff;border:1px solid #e5ebe5;border-radius:12px;overflow:hidden;"><tr><td style="padding:26px 32px;background:#294b3a;color:#ffffff;"><div style="font-size:12px;letter-spacing:2px;font-weight:bold;color:#c7d8ca;">STAYFLOW · MAISON ÉTOILE</div><div style="margin-top:18px;font-family:Georgia,serif;font-size:28px;line-height:1.2;">{Encode(titre)}</div></td></tr><tr><td style="padding:28px 32px 10px;"><p style="margin:0 0 12px;font-size:16px;">Bonjour {Encode(prenom)},</p><p style="margin:0 0 22px;font-size:14px;line-height:1.7;color:#68766c;">{Encode(introduction)}</p><div style="margin-bottom:8px;font-size:11px;letter-spacing:1px;font-weight:bold;color:#66816d;">RÉFÉRENCE DE RÉSERVATION</div><div style="margin-bottom:22px;font-size:18px;font-weight:bold;">{Encode(reference)}</div><table role="presentation" cellpadding="0" cellspacing="0" width="100%" style="border:1px solid #e8eee8;border-radius:8px;font-size:14px;">{rows}</table><p style="margin:24px 0 0;font-size:13px;line-height:1.6;color:#718078;">Merci d’avoir choisi Maison Étoile. Notre équipe reste à votre disposition pour toute question.</p></td></tr><tr><td style="padding:18px 32px;background:#f8faf7;border-top:1px solid #e8eee8;font-size:11px;color:#87948c;">StayFlow · Maison Étoile<br>Message automatique, merci de ne pas répondre directement.</td></tr></table></body></html>""";
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
