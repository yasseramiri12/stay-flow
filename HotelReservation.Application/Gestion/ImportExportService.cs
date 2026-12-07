using System.Globalization;
using System.Text;
using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Gestion;

public class ImportExportService
{
    private readonly IReservationRepository _reservations;
    private readonly IChambreRepository _chambres;
    private readonly ITypeChambreRepository _typesChambre;

    public ImportExportService(
        IReservationRepository reservations,
        IChambreRepository chambres,
        ITypeChambreRepository typesChambre)
    {
        _reservations = reservations;
        _chambres = chambres;
        _typesChambre = typesChambre;
    }

    public async Task<string> ExporterReservationsCsvAsync(
        StatutReservation? statut = null,
        DateTime? du = null,
        DateTime? au = null,
        CancellationToken ct = default)
    {
        var reservations = await _reservations.RechercherAsync(statut, du, au, ct);
        var sb = new StringBuilder();
        sb.AppendLine("Id;Reference;DateArrivee;DateDepart;NbPersonnes;Statut;MontantTotal;ClientId");

        foreach (var r in reservations)
        {
            sb.AppendLine(string.Join(";",
                r.Id,
                EchapperCsv(r.Reference),
                r.DateArrivee.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                r.DateDepart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                r.NbPersonnes,
                r.Statut,
                r.MontantTotal.ToString("0.00", CultureInfo.InvariantCulture),
                r.ClientId));
        }

        return sb.ToString();
    }

    public async Task<string> ExporterChambresCsvAsync(CancellationToken ct = default)
    {
        var chambres = await _chambres.ListerToutesAsync(ct);
        var sb = new StringBuilder();
        sb.AppendLine("Id;Numero;Etage;Statut;TypeChambreId");

        foreach (var c in chambres)
        {
            sb.AppendLine(string.Join(";",
                c.Id,
                EchapperCsv(c.Numero),
                c.Etage,
                c.Statut,
                c.TypeChambreId));
        }

        return sb.ToString();
    }

    public async Task<int> ImporterChambresCsvAsync(string csvContent, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(csvContent))
            return 0;

        var types = await _typesChambre.ListerAvecReglesEtImagesAsync(ct);
        var typesParId = types.ToDictionary(t => t.Id);
        var importees = 0;

        using var reader = new StringReader(csvContent);
        string? line;
        var isHeader = true;

        while ((line = await reader.ReadLineAsync(ct)) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (isHeader && line.StartsWith("Numero;", StringComparison.OrdinalIgnoreCase))
            {
                isHeader = false;
                continue;
            }
            isHeader = false;

            var parts = line.Split(';');
            if (parts.Length < 3)
                throw new FormatException($"Ligne CSV invalide : '{line}'. Format attendu : Numero;Etage;TypeChambreId");

            var numero = parts[0].Trim();
            var etage = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
            var typeId = Guid.Parse(parts[2].Trim());

            if (!typesParId.ContainsKey(typeId))
                throw new InvalidOperationException($"Type de chambre inconnu lors de l'import : {typeId}.");

            if (await _chambres.ObtenirParNumeroAsync(numero, ct) is not null)
                continue;

            var chambre = new Chambre(numero, etage, typeId);
            await _chambres.AjouterAsync(chambre, ct);
            importees++;
        }

        return importees;
    }

    private static string EchapperCsv(string value)
    {
        if (value.Contains(';') || value.Contains('"'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
