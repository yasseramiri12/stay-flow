using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using HotelReservation.Application.Abstractions;
using QRCoder;

namespace HotelReservation.Infrastructure.Messaging;

public sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = "noreply@stayflow.local";
    public string FromName { get; set; } = "StayFlow Hotel";
}

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;

    public SmtpEmailSender(SmtpOptions options)
    {
        _options = options;
    }

    public async Task EnvoyerAsync(string destinataire, string sujet, string corps, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Host))
        {
            throw new InvalidOperationException("Aucun serveur SMTP n'est configuré. Configurez Smtp:Host et les identifiants avant l'envoi.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromEmail, _options.FromName),
            Subject = sujet,
            Body = "Votre réservation StayFlow a été mise à jour. Consultez la version HTML de ce message pour les détails.",
            IsBodyHtml = false,
            BodyEncoding = Encoding.UTF8,
            SubjectEncoding = Encoding.UTF8
        };
        message.To.Add(destinataire);

        var html = corps;
        var qrMatch = Regex.Match(html, "data-qr-token=\"([^\"]+)\"", RegexOptions.CultureInvariant);
        LinkedResource? qrResource = null;
        MemoryStream? qrStream = null;
        if (qrMatch.Success)
        {
            var token = WebUtility.HtmlDecode(qrMatch.Groups[1].Value);
            html = html.Remove(qrMatch.Groups[0].Index, qrMatch.Groups[0].Length)
                .Insert(qrMatch.Groups[0].Index, "");
            using var generator = new QRCodeGenerator();
            using var qrData = generator.CreateQrCode(token, QRCodeGenerator.ECCLevel.M);
            qrStream = new MemoryStream(new PngByteQRCode(qrData).GetGraphic(8));
            qrResource = new LinkedResource(qrStream, "image/png")
            {
                ContentId = "stayflow-reservation-qr",
                TransferEncoding = System.Net.Mime.TransferEncoding.Base64
            };
        }

        using var htmlView = AlternateView.CreateAlternateViewFromString(html, Encoding.UTF8, "text/html");
        if (qrResource is not null)
        {
            htmlView.LinkedResources.Add(qrResource);
            message.AlternateViews.Add(htmlView);
        }
        else
        {
            message.AlternateViews.Add(htmlView);
        }

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl
        };

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            client.Credentials = new NetworkCredential(_options.Username, _options.Password);
        }

        await client.SendMailAsync(message, ct);
        qrResource?.Dispose();
        qrStream?.Dispose();
    }
}
