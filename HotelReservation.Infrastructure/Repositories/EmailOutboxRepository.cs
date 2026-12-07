using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class EmailOutboxRepository : IEmailOutboxRepository
{
    private readonly MySqlConnectionContext _context;

    public EmailOutboxRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task AjouterAsync(EmailOutbox email, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO EmailOutbox (Id, Destinataire, Sujet, Corps, Statut, Tentatives, DateEnvoi, ReservationId)
            VALUES (@id, @destinataire, @sujet, @corps, @statut, @tentatives, @dateEnvoi, @reservationId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", email.Id);
        cmd.Parameters.AddWithValue("@destinataire", email.Destinataire);
        cmd.Parameters.AddWithValue("@sujet", email.Sujet);
        cmd.Parameters.AddWithValue("@corps", email.Corps);
        cmd.Parameters.AddWithValue("@statut", email.Statut.ToString());
        cmd.Parameters.AddWithValue("@tentatives", email.Tentatives);
        cmd.Parameters.AddWithValue("@dateEnvoi", (object?)email.DateEnvoi ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@reservationId", email.ReservationId);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<List<EmailOutbox>> ListerAEnvoyerAsync(int limite = 50, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Destinataire, Sujet, Corps, Statut, Tentatives, DateEnvoi, ReservationId
            FROM EmailOutbox
            WHERE Statut = @enAttente
               OR (Statut = @echec AND Tentatives < 3)
            ORDER BY Tentatives, Id
            LIMIT @limite
            """;

        var list = new List<EmailOutbox>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@enAttente", StatutEnvoi.EnAttente.ToString());
        cmd.Parameters.AddWithValue("@echec", StatutEnvoi.Echec.ToString());
        cmd.Parameters.AddWithValue("@limite", limite);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var ordDateEnvoi = reader.GetOrdinal("DateEnvoi");

        while (await reader.ReadAsync(ct))
        {
            list.Add(EmailOutbox.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetString("Destinataire"),
                reader.GetString("Sujet"),
                reader.GetString("Corps"),
                Enum.Parse<StatutEnvoi>(reader.GetString("Statut")),
                reader.GetInt32("Tentatives"),
                reader.IsDBNull(ordDateEnvoi) ? null : reader.GetDateTime(ordDateEnvoi),
                reader.GetGuid("ReservationId")));
        }

        return list;
    }

    public async Task MettreAJourAsync(EmailOutbox email, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE EmailOutbox
            SET Statut = @statut,
                Tentatives = @tentatives,
                DateEnvoi = @dateEnvoi
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", email.Id);
        cmd.Parameters.AddWithValue("@statut", email.Statut.ToString());
        cmd.Parameters.AddWithValue("@tentatives", email.Tentatives);
        cmd.Parameters.AddWithValue("@dateEnvoi", (object?)email.DateEnvoi ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync(ct);
    }
}
