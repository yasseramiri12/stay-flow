using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class NuitChambreRepository : INuitChambreRepository
{
    private const int MySqlDuplicateKeyError = 1062;
    private readonly MySqlConnectionContext _context;

    public NuitChambreRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<NuitChambre?> ObtenirParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Date, Etat, PrixApplique, ChambreId, ReservationId
            FROM NuitsChambre
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireNuit(reader) : null;
    }

    public async Task<List<NuitChambre>> ObtenirParChambreEtPeriodeAsync(
        Guid chambreId,
        DateTime arrivee,
        DateTime depart,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Date, Etat, PrixApplique, ChambreId, ReservationId
            FROM NuitsChambre
            WHERE ChambreId = @chambreId
              AND Date >= @arrivee
              AND Date < @depart
            """;

        var result = new List<NuitChambre>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@chambreId", chambreId);
        cmd.Parameters.AddWithValue("@arrivee", arrivee.Date);
        cmd.Parameters.AddWithValue("@depart", depart.Date);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            result.Add(LireNuit(reader));
        }

        return result;
    }

    public async Task<List<NuitChambre>> ListerParPeriodeAsync(
        DateTime debut,
        DateTime fin,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Date, Etat, PrixApplique, ChambreId, ReservationId
            FROM NuitsChambre
            WHERE Date >= @debut
              AND Date < @fin
            ORDER BY Date
            """;

        var result = new List<NuitChambre>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@debut", debut.Date);
        cmd.Parameters.AddWithValue("@fin", fin.Date);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            result.Add(LireNuit(reader));
        }

        return result;
    }

    public async Task AjouterAsync(NuitChambre nuit, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO NuitsChambre (Id, Date, Etat, PrixApplique, ChambreId, ReservationId)
            VALUES (@id, @date, @etat, @prixApplique, @chambreId, @reservationId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", nuit.Id);
        cmd.Parameters.AddWithValue("@date", nuit.Date);
        cmd.Parameters.AddWithValue("@etat", nuit.Etat.ToString());
        cmd.Parameters.AddWithValue("@prixApplique", nuit.PrixApplique);
        cmd.Parameters.AddWithValue("@chambreId", nuit.ChambreId);
        cmd.Parameters.AddWithValue("@reservationId", (object?)nuit.ReservationId ?? DBNull.Value);

        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            throw new AucuneDisponibiliteException();
        }
    }

    public async Task<bool> ReserverExistanteAsync(NuitChambre nuit, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE NuitsChambre
            SET Etat = @etat,
                PrixApplique = @prixApplique,
                ReservationId = @reservationId
            WHERE Id = @id
              AND Etat = @libre
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", nuit.Id);
        cmd.Parameters.AddWithValue("@etat", nuit.Etat.ToString());
        cmd.Parameters.AddWithValue("@prixApplique", nuit.PrixApplique);
        cmd.Parameters.AddWithValue("@reservationId", (object?)nuit.ReservationId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@libre", EtatNuit.Libre.ToString());

        var rows = await cmd.ExecuteNonQueryAsync(ct);
        return rows > 0;
    }

    public async Task MettreAJourEtatAsync(NuitChambre nuit, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE NuitsChambre
            SET Etat = @etat
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", nuit.Id);
        cmd.Parameters.AddWithValue("@etat", nuit.Etat.ToString());
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task LibererAsync(NuitChambre nuit, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE NuitsChambre
            SET Etat = @etat,
                ReservationId = NULL
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", nuit.Id);
        cmd.Parameters.AddWithValue("@etat", nuit.Etat.ToString());

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static NuitChambre LireNuit(MySqlDataReader reader)
    {
        var ordReservationId = reader.GetOrdinal("ReservationId");
        return NuitChambre.Reconstituer(
            reader.GetGuid("Id"),
            reader.GetDateTime("Date"),
            Enum.Parse<EtatNuit>(reader.GetString("Etat")),
            reader.GetDecimal("PrixApplique"),
            reader.GetGuid("ChambreId"),
            reader.IsDBNull(ordReservationId) ? null : reader.GetGuid(ordReservationId));
    }
}
