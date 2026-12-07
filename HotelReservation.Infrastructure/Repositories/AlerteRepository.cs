using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class AlerteRepository : IAlerteRepository
{
    private readonly MySqlConnectionContext _context;

    public AlerteRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<Alerte?> ObtenirParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Type, Message, Severite, EstLue, DateCreation, ReservationId
            FROM Alertes
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireAlerte(reader) : null;
    }

    public async Task<bool> ExisteNonLueAsync(TypeAlerte type, Guid reservationId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM Alertes
            WHERE Type = @type
              AND ReservationId = @reservationId
              AND EstLue = 0
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@type", type.ToString());
        cmd.Parameters.AddWithValue("@reservationId", reservationId);

        var count = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(count) > 0;
    }

    public async Task<List<Alerte>> ListerNonLuesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Type, Message, Severite, EstLue, DateCreation, ReservationId
            FROM Alertes
            WHERE EstLue = 0
            ORDER BY DateCreation DESC
            """;

        var list = new List<Alerte>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(LireAlerte(reader));
        }
        return list;
    }

    public async Task<List<Alerte>> ListerToutesAsync(int limite = 100, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Type, Message, Severite, EstLue, DateCreation, ReservationId
            FROM Alertes
            ORDER BY DateCreation DESC
            LIMIT @limite
            """;

        var list = new List<Alerte>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@limite", limite);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(LireAlerte(reader));
        }
        return list;
    }

    public async Task AjouterAsync(Alerte alerte, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Alertes (Id, Type, Message, Severite, EstLue, DateCreation, ReservationId)
            VALUES (@id, @type, @message, @severite, @estLue, @dateCreation, @reservationId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", alerte.Id);
        cmd.Parameters.AddWithValue("@type", alerte.Type.ToString());
        cmd.Parameters.AddWithValue("@message", alerte.Message);
        cmd.Parameters.AddWithValue("@severite", alerte.Severite.ToString());
        cmd.Parameters.AddWithValue("@estLue", alerte.EstLue);
        cmd.Parameters.AddWithValue("@dateCreation", alerte.DateCreation);
        cmd.Parameters.AddWithValue("@reservationId", alerte.ReservationId);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MarquerCommeLueAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = "UPDATE Alertes SET EstLue = 1 WHERE Id = @id";

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static Alerte LireAlerte(MySqlDataReader reader) =>
        Alerte.Reconstituer(
            reader.GetGuid("Id"),
            Enum.Parse<TypeAlerte>(reader.GetString("Type")),
            reader.GetString("Message"),
            Enum.Parse<Severite>(reader.GetString("Severite")),
            reader.GetBoolean("EstLue"),
            reader.GetDateTime("DateCreation"),
            reader.GetGuid("ReservationId"));
}
