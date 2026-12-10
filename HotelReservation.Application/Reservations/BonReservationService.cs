using System.Globalization;
using System.Text;
using QRCoder;
using HotelReservation.Application.Abstractions;

namespace HotelReservation.Application.Reservations;

public record BonReservationDto(
    Guid ReservationId,
    string Reference,
    string ClientNomComplet,
    string ClientEmail,
    string NumeroChambre,
    DateTime DateArrivee,
    DateTime DateDepart,
    int NbPersonnes,
    decimal MontantTotal,
    decimal SoldeRestant,
    string JetonQr,
    byte[] PdfBytes);

public class BonReservationService
{
    private readonly IReservationRepository _reservations;
    private readonly IClientRepository _clients;

    public BonReservationService(IReservationRepository reservations, IClientRepository clients)
    {
        _reservations = reservations;
        _clients = clients;
    }

    public async Task<BonReservationDto> GenererBonAsync(Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await _reservations.ObtenirAvecDetailsAsync(reservationId, ct)
            ?? throw new KeyNotFoundException($"Réservation introuvable : {reservationId}.");

        var client = await _clients.ObtenirParIdAsync(reservation.ClientId, ct);
        var clientNom = client is null ? reservation.ClientId.ToString() : $"{client.Prenom} {client.Nom}";
        var clientEmail = client?.Email ?? string.Empty;
        var numeroChambre = reservation.NuitsChambres.Select(n => n.Chambre?.Numero).FirstOrDefault(n => !string.IsNullOrEmpty(n)) ?? "-";
        var solde = reservation.CalculerSolde();

        var pdfBytes = ConstruireBonPdf(
            reservation.Reference, clientNom, clientEmail, numeroChambre,
            reservation.DateArrivee, reservation.DateDepart, reservation.NbPersonnes,
            reservation.Statut.ToString(), reservation.MontantTotal, solde, reservation.JetonQr);

        return new BonReservationDto(
            reservation.Id,
            reservation.Reference,
            clientNom,
            clientEmail,
            numeroChambre,
            reservation.DateArrivee,
            reservation.DateDepart,
            reservation.NbPersonnes,
            reservation.MontantTotal,
            solde,
            reservation.JetonQr,
            pdfBytes);
    }

    private static byte[] ConstruireBonPdf(string reference, string client, string email, string chambre,
        DateTime arrivee, DateTime depart, int personnes, string statut, decimal total, decimal solde, string? jetonQr)
    {
        var sbContent = new StringBuilder();
        void Rect(int x, int y, int width, int height, string color)
            => sbContent.AppendLine($"{color} rg {x} {y} {width} {height} re f");
        void Text(int x, int y, string value, int size = 11, bool bold = false, string color = "0.16 0.23 0.19")
            => sbContent.AppendLine($"BT /{(bold ? "F2" : "F1")} {size} Tf {color} rg 1 0 0 1 {x} {y} Tm ({EchapperPdf(value)}) Tj ET");
        void Field(int x, int y, string label, string value)
        {
            Text(x, y, label.ToUpperInvariant(), 8, true, "0.43 0.52 0.46");
            Text(x, y - 19, value, 12);
        }
        void DrawQrCode(string token, int x, int y, int boxSize)
        {
            using var generator = new QRCodeGenerator();
            // The token is long; low error correction keeps the matrix compact enough to scan from print.
            using var data = generator.CreateQrCode(token, QRCodeGenerator.ECCLevel.L);
            var matrix = data.ModuleMatrix;
            var modules = matrix.Count;
            var quietZone = 4;
            var totalModules = modules + quietZone * 2;
            Rect(x, y, boxSize, boxSize, "1 1 1");
            for (var row = 0; row < modules; row++)
            for (var col = 0; col < modules; col++)
            {
                if (!matrix[row][col]) continue;
                var left = (int)Math.Floor((col + quietZone) * boxSize / (double)totalModules);
                var right = (int)Math.Floor((col + quietZone + 1) * boxSize / (double)totalModules);
                var top = (int)Math.Floor((row + quietZone + 1) * boxSize / (double)totalModules);
                var bottom = boxSize - top;
                Rect(x + left, y + bottom, right - left, top - (int)Math.Floor((row + quietZone) * boxSize / (double)totalModules), "0.10 0.16 0.12");
            }
        }

        // Deep green masthead, reference badge, then clearly grouped booking details.
        Rect(0, 690, 595, 152, "0.16 0.27 0.21");
        Rect(40, 812, 24, 2, "0.72 0.77 0.60");
        Text(40, 783, "STAYFLOW  /  MAISON ETOILE", 9, true, "0.78 0.85 0.78");
        Text(40, 740, "Bon de reservation", 25, true, "1 1 1");
        Text(40, 716, "Votre sejour, confirme en un seul endroit.", 10, false, "0.86 0.91 0.86");
        Rect(405, 760, 150, 40, "0.23 0.36 0.28");
        Text(417, 784, "REFERENCE", 7, true, "0.78 0.85 0.78");
        Text(417, 768, reference, 11, true, "1 1 1");

        Text(40, 660, "INFORMATIONS CLIENT", 9, true, "0.33 0.49 0.38");
        Rect(40, 606, 515, 40, "0.96 0.97 0.95");
        Field(54, 629, "Client", client);
        Field(325, 629, "Adresse e-mail", email);

        Text(40, 573, "DETAILS DU SEJOUR", 9, true, "0.33 0.49 0.38");
        Rect(40, 470, 515, 86, "0.96 0.97 0.95");
        Field(54, 535, "Arrivee", arrivee.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        Field(222, 535, "Depart", depart.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
        Field(390, 535, "Chambre", chambre);
        Field(54, 495, "Voyageurs", personnes.ToString(CultureInfo.InvariantCulture));
        Field(222, 495, "Statut", statut);

        Text(40, 455, "RECAPITULATIF", 9, true, "0.33 0.49 0.38");
        Rect(40, 365, 515, 74, "0.96 0.97 0.95");
        Text(56, 411, "Montant total", 11);
        Text(430, 411, $"{total.ToString("0.00", CultureInfo.InvariantCulture)} MAD", 12, true);
        Rect(56, 397, 483, 1, "0.85 0.89 0.85");
        Text(56, 377, "Solde restant", 11, true);
        Text(430, 377, $"{solde.ToString("0.00", CultureInfo.InvariantCulture)} MAD", 12, true, "0.25 0.47 0.33");

        Rect(40, 240, 515, 103, "0.91 0.95 0.91");
        Text(56, 322, "ACCES ET VERIFICATION", 8, true, "0.33 0.49 0.38");
        Text(56, 302, string.IsNullOrWhiteSpace(jetonQr)
            ? "Le QR code sera disponible apres confirmation de la reservation."
            : "Presentez ce QR code a la reception pour verifier votre reservation.", 9);
        if (!string.IsNullOrWhiteSpace(jetonQr))
            DrawQrCode(jetonQr, 430, 242, 98);
        Text(40, 220, "Merci d'avoir choisi Maison Etoile.", 12, true);
        Text(40, 202, "Presentez cette confirmation a la reception lors de votre arrivee.", 9, false, "0.43 0.52 0.46");
        Rect(40, 50, 515, 1, "0.87 0.90 0.87");
        Text(40, 34, "STAYFLOW  |  MAISON ETOILE", 8, true, "0.43 0.52 0.46");
        Text(440, 34, reference, 8, false, "0.43 0.52 0.46");

        var streamText = sbContent.ToString();
        var streamByteCount = Encoding.ASCII.GetByteCount(streamText);

        var pdf = new StringBuilder();
        var offsets = new List<int>();

        pdf.Append("%PDF-1.4\n");

        void AddObject(int id, string body)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
            pdf.Append($"{id} 0 obj\n{body}\nendobj\n");
        }

        AddObject(1, "<< /Type /Catalog /Pages 2 0 R >>");
        AddObject(2, "<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        AddObject(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R /F2 6 0 R >> >> >>");
        AddObject(4, $"<< /Length {streamByteCount} >>\nstream\n{streamText}endstream");
        AddObject(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        AddObject(6, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");

        var xrefOffset = Encoding.ASCII.GetByteCount(pdf.ToString());
        pdf.Append($"xref\n0 {offsets.Count + 1}\n");
        pdf.Append("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append($"{offset:D10} 00000 n \n");
        }
        pdf.Append($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    private static string EchapperPdf(string texte)
    {
        var ascii = new StringBuilder(texte.Length);
        foreach (var ch in texte)
        {
            if (ch is '\\' or '(' or ')')
                ascii.Append('\\').Append(ch);
            else if (ch >= 32 && ch <= 126)
                ascii.Append(ch);
            else
                ascii.Append('?');
        }
        return ascii.ToString();
    }
}
