using System.Text;
using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class PaiementRepository : IPaiementRepository
{
    private readonly MySqlConnectionContext _context;

    public PaiementRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<Paiement?> ObtenirParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Montant, ModePaiement, Statut, DatePaiement, ReservationId
            FROM Paiements
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LirePaiement(reader) : null;
    }

    public async Task<List<Paiement>> ListerParReservationAsync(Guid reservationId, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Montant, ModePaiement, Statut, DatePaiement, ReservationId
            FROM Paiements
            WHERE ReservationId = @reservationId
            ORDER BY DatePaiement DESC
            """;

        var list = new List<Paiement>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@reservationId", reservationId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(LirePaiement(reader));
        }
        return list;
    }

    public async Task<decimal> SommeValideeAsync(DateTime? du = null, DateTime? au = null, CancellationToken ct = default)
    {
        var sql = new StringBuilder("""
            SELECT COALESCE(SUM(Montant), 0)
            FROM Paiements
            WHERE Statut = @valide
            """);

        if (du.HasValue)
            sql.Append(" AND DatePaiement >= @du");
        if (au.HasValue)
            sql.Append(" AND DatePaiement <= @au");

        await using var cmd = await _context.CreateCommandAsync(sql.ToString(), ct);
        cmd.Parameters.AddWithValue("@valide", StatutPaiement.Valide.ToString());
        if (du.HasValue)
            cmd.Parameters.AddWithValue("@du", du.Value);
        if (au.HasValue)
            cmd.Parameters.AddWithValue("@au", au.Value);

        var scalar = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToDecimal(scalar);
    }

    public async Task AjouterAsync(Paiement paiement, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Paiements (Id, Montant, ModePaiement, Statut, DatePaiement, ReservationId)
            VALUES (@id, @montant, @modePaiement, @statut, @datePaiement, @reservationId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", paiement.Id);
        cmd.Parameters.AddWithValue("@montant", paiement.Montant);
        cmd.Parameters.AddWithValue("@modePaiement", paiement.ModePaiement.ToString());
        cmd.Parameters.AddWithValue("@statut", paiement.Statut.ToString());
        cmd.Parameters.AddWithValue("@datePaiement", paiement.DatePaiement);
        cmd.Parameters.AddWithValue("@reservationId", paiement.ReservationId);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MettreAJourStatutAsync(Paiement paiement, CancellationToken ct = default)
    {
        const string sql = "UPDATE Paiements SET Statut = @statut WHERE Id = @id";

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", paiement.Id);
        cmd.Parameters.AddWithValue("@statut", paiement.Statut.ToString());

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static Paiement LirePaiement(MySqlDataReader reader) =>
        Paiement.Reconstituer(
            reader.GetGuid("Id"),
            reader.GetDecimal("Montant"),
            Enum.Parse<ModePaiement>(reader.GetString("ModePaiement")),
            Enum.Parse<StatutPaiement>(reader.GetString("Statut")),
            reader.GetDateTime("DatePaiement"),
            reader.GetGuid("ReservationId"));
}
