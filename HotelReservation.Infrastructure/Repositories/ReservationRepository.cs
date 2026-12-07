using System.Text;
using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class ReservationRepository : IReservationRepository
{
    private const int MySqlDuplicateKeyError = 1062;
    private readonly MySqlConnectionContext _context;

    public ReservationRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<Reservation?> ObtenirAvecDetailsAsync(Guid id, CancellationToken ct = default)
    {
        var header = await ChargerEnteteAsync(id, ct);
        if (header is null)
            return null;

        var nuits = await ChargerNuitsAvecChambresAsync(id, ct);
        var paiements = await ChargerPaiementsAsync(id, ct);

        return Reconstruire(header.Value, nuits, paiements);
    }

    public async Task<Reservation?> ObtenirAvecPaiementsAsync(Guid id, CancellationToken ct = default)
    {
        var header = await ChargerEnteteAsync(id, forUpdate: false, ct);
        if (header is null)
            return null;

        var paiements = await ChargerPaiementsAsync(id, ct);

        return Reconstruire(header.Value, nuits: null, paiements);
    }

    public async Task<Reservation?> ObtenirAvecPaiementsPourMiseAJourAsync(Guid id, CancellationToken ct = default)
    {
        var header = await ChargerEnteteAsync(id, forUpdate: true, ct);
        if (header is null)
            return null;

        var paiements = await ChargerPaiementsAsync(id, ct);

        return Reconstruire(header.Value, nuits: null, paiements);
    }

    public async Task<Reservation?> ObtenirParReferenceAsync(string reference, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Reference, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, JetonQr, ClientId, EmployeId
            FROM Reservations
            WHERE Reference = @reference
            """;

        ReservationHeader? header = null;
        await using (var cmd = await _context.CreateCommandAsync(sql, ct))
        {
            cmd.Parameters.AddWithValue("@reference", reference);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
                header = LireEntete(reader);
        }

        if (header is null)
            return null;

        var nuits = await ChargerNuitsAvecChambresAsync(header.Value.Id, ct);
        var paiements = await ChargerPaiementsAsync(header.Value.Id, ct);
        return Reconstruire(header.Value, nuits, paiements);
    }

    public async Task<List<Reservation>> ListerParClientAsync(Guid clientId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Reference, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, JetonQr, ClientId, EmployeId
            FROM Reservations
            WHERE ClientId = @clientId
            ORDER BY DateArrivee DESC
            """;

        var headers = new List<ReservationHeader>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@clientId", clientId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            headers.Add(LireEntete(reader));
        }

        return headers.Select(h => Reconstruire(h, null, null)).ToList();
    }

    public async Task<List<Reservation>> RechercherAsync(
        StatutReservation? statut = null,
        DateTime? du = null,
        DateTime? au = null,
        CancellationToken ct = default)
    {
        var sql = new StringBuilder("""
            SELECT Id, Reference, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, JetonQr, ClientId, EmployeId
            FROM Reservations
            WHERE 1 = 1
            """);

        if (statut.HasValue)
            sql.Append(" AND Statut = @statut");
        if (du.HasValue)
            sql.Append(" AND DateDepart >= @du");
        if (au.HasValue)
            sql.Append(" AND DateArrivee <= @au");

        sql.Append(" ORDER BY DateArrivee DESC");

        var headers = new List<ReservationHeader>();
        await using var cmd = await _context.CreateCommandAsync(sql.ToString(), ct);
        if (statut.HasValue)
            cmd.Parameters.AddWithValue("@statut", statut.Value.ToString());
        if (du.HasValue)
            cmd.Parameters.AddWithValue("@du", du.Value.Date);
        if (au.HasValue)
            cmd.Parameters.AddWithValue("@au", au.Value.Date);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            headers.Add(LireEntete(reader));
        }

        return headers.Select(h => Reconstruire(h, null, null)).ToList();
    }

    public async Task AjouterAsync(Reservation reservation, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Reservations
                (Id, Reference, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, JetonQr, ClientId, EmployeId)
            VALUES
                (@id, @reference, @dateArrivee, @dateDepart, @nbPersonnes, @statut, @montantTotal, @jetonQr, @clientId, @employeId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", reservation.Id);
        cmd.Parameters.AddWithValue("@reference", reservation.Reference);
        cmd.Parameters.AddWithValue("@dateArrivee", reservation.DateArrivee);
        cmd.Parameters.AddWithValue("@dateDepart", reservation.DateDepart);
        cmd.Parameters.AddWithValue("@nbPersonnes", reservation.NbPersonnes);
        cmd.Parameters.AddWithValue("@statut", reservation.Statut.ToString());
        cmd.Parameters.AddWithValue("@montantTotal", reservation.MontantTotal);
        cmd.Parameters.AddWithValue("@jetonQr", reservation.JetonQr);
        cmd.Parameters.AddWithValue("@clientId", reservation.ClientId);
        cmd.Parameters.AddWithValue("@employeId", (object?)reservation.EmployeId ?? DBNull.Value);

        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            throw new ReferenceDejaUtiliseeException(reservation.Reference);
        }
    }

    public async Task MettreAJourStatutAsync(Reservation reservation, CancellationToken ct = default)
    {
        const string sql = "UPDATE Reservations SET Statut = @statut WHERE Id = @id";

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", reservation.Id);
        cmd.Parameters.AddWithValue("@statut", reservation.Statut.ToString());

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MettreAJourEmployeEtJetonAsync(Reservation reservation, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Reservations
            SET EmployeId = @employeId,
                JetonQr = @jetonQr
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", reservation.Id);
        cmd.Parameters.AddWithValue("@employeId", (object?)reservation.EmployeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@jetonQr", reservation.JetonQr);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private Task<ReservationHeader?> ChargerEnteteAsync(Guid id, CancellationToken ct) =>
        ChargerEnteteAsync(id, forUpdate: false, ct);

    private async Task<ReservationHeader?> ChargerEnteteAsync(Guid id, bool forUpdate, CancellationToken ct)
    {
        var sql = forUpdate
            ? """
              SELECT Id, Reference, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, JetonQr, ClientId, EmployeId
              FROM Reservations
              WHERE Id = @id
              FOR UPDATE
              """
            : """
              SELECT Id, Reference, DateArrivee, DateDepart, NbPersonnes, Statut, MontantTotal, JetonQr, ClientId, EmployeId
              FROM Reservations
              WHERE Id = @id
              """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireEntete(reader) : null;
    }

    private static ReservationHeader LireEntete(MySqlDataReader reader)
    {
        var ordEmploye = reader.GetOrdinal("EmployeId");

        return new ReservationHeader(
            reader.GetGuid("Id"),
            reader.GetString("Reference"),
            reader.GetDateTime("DateArrivee"),
            reader.GetDateTime("DateDepart"),
            reader.GetInt32("NbPersonnes"),
            Enum.Parse<StatutReservation>(reader.GetString("Statut")),
            reader.GetDecimal("MontantTotal"),
            reader.GetString("JetonQr"),
            reader.GetGuid("ClientId"),
            reader.IsDBNull(ordEmploye) ? null : reader.GetGuid(ordEmploye));
    }

    private async Task<List<NuitChambre>> ChargerNuitsAvecChambresAsync(Guid reservationId, CancellationToken ct)
    {
        const string sql = """
            SELECT n.Id, n.Date, n.Etat, n.PrixApplique, n.ChambreId, n.ReservationId,
                   c.Numero, c.Etage, c.Statut AS ChambreStatut, c.TypeChambreId
            FROM NuitsChambre n
            INNER JOIN Chambres c ON c.Id = n.ChambreId
            WHERE n.ReservationId = @reservationId
            """;

        var nuits = new List<NuitChambre>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@reservationId", reservationId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var ordReservation = reader.GetOrdinal("ReservationId");

        while (await reader.ReadAsync(ct))
        {
            var chambreId = reader.GetGuid("ChambreId");
            var chambre = Chambre.Reconstituer(
                chambreId,
                reader.GetString("Numero"),
                reader.GetInt32("Etage"),
                Enum.Parse<StatutChambre>(reader.GetString("ChambreStatut")),
                reader.GetGuid("TypeChambreId"));

            nuits.Add(NuitChambre.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetDateTime("Date"),
                Enum.Parse<EtatNuit>(reader.GetString("Etat")),
                reader.GetDecimal("PrixApplique"),
                chambreId,
                reader.IsDBNull(ordReservation) ? null : reader.GetGuid(ordReservation),
                chambre));
        }

        return nuits;
    }

    private async Task<List<Paiement>> ChargerPaiementsAsync(Guid reservationId, CancellationToken ct)
    {
        const string sql = """
            SELECT Id, Montant, ModePaiement, Statut, DatePaiement, ReservationId
            FROM Paiements
            WHERE ReservationId = @reservationId
            """;

        var paiements = new List<Paiement>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@reservationId", reservationId);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            paiements.Add(Paiement.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetDecimal("Montant"),
                Enum.Parse<ModePaiement>(reader.GetString("ModePaiement")),
                Enum.Parse<StatutPaiement>(reader.GetString("Statut")),
                reader.GetDateTime("DatePaiement"),
                reader.GetGuid("ReservationId")));
        }

        return paiements;
    }

    private static Reservation Reconstruire(
        ReservationHeader h,
        IEnumerable<NuitChambre>? nuits,
        IEnumerable<Paiement>? paiements) =>
        Reservation.Reconstituer(
            h.Id, h.Reference, h.DateArrivee, h.DateDepart, h.NbPersonnes,
            h.Statut, h.MontantTotal, h.JetonQr, h.ClientId, h.EmployeId,
            nuits, paiements);

    private readonly record struct ReservationHeader(
        Guid Id,
        string Reference,
        DateTime DateArrivee,
        DateTime DateDepart,
        int NbPersonnes,
        StatutReservation Statut,
        decimal MontantTotal,
        string JetonQr,
        Guid ClientId,
        Guid? EmployeId);
}
