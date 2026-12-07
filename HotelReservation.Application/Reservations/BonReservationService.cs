using System.Globalization;
using System.Text;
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

        var lignes = new[]
        {
            "StayFlow - Bon de reservation",
            $"Reference : {reservation.Reference}",
            $"Client : {clientNom} ({clientEmail})",
            $"Chambre : {numeroChambre}",
            $"Arrivee : {reservation.DateArrivee:yyyy-MM-dd}",
            $"Depart : {reservation.DateDepart:yyyy-MM-dd}",
            $"Personnes : {reservation.NbPersonnes}",
            $"Statut : {reservation.Statut}",
            $"Montant total : {reservation.MontantTotal.ToString("0.00", CultureInfo.InvariantCulture)}",
            $"Solde restant : {solde.ToString("0.00", CultureInfo.InvariantCulture)}",
            $"Jeton QR : {(string.IsNullOrWhiteSpace(reservation.JetonQr) ? "(non confirme)" : reservation.JetonQr)}"
        };

        var pdfBytes = ConstruirePdfSimple(lignes);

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

    private static byte[] ConstruirePdfSimple(IEnumerable<string> lignes)
    {
        var sbContent = new StringBuilder();
        sbContent.AppendLine("BT");
        sbContent.AppendLine("/F1 12 Tf");
        sbContent.AppendLine("50 760 Td");

        var first = true;
        foreach (var ligne in lignes)
        {
            if (!first)
                sbContent.AppendLine("0 -18 Td");
            first = false;

            var escaped = EchapperPdf(ligne);
            sbContent.AppendLine($"({escaped}) Tj");
        }
        sbContent.AppendLine("ET");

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
        AddObject(3, "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>");
        AddObject(4, $"<< /Length {streamByteCount} >>\nstream\n{streamText}endstream");
        AddObject(5, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");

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
