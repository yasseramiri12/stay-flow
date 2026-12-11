using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class ChambreRepository : IChambreRepository
{
    private const int MySqlDuplicateKeyError = 1062;
    private readonly MySqlConnectionContext _context;

    public ChambreRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<Chambre?> ObtenirParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Numero, Etage, Statut, TypeChambreId
            FROM Chambres
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireChambre(reader) : null;
    }

    public async Task<Chambre?> ObtenirParNumeroAsync(string numero, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Numero, Etage, Statut, TypeChambreId
            FROM Chambres
            WHERE Numero = @numero
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@numero", numero);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireChambre(reader) : null;
    }

    public async Task<List<Chambre>> ListerToutesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Numero, Etage, Statut, TypeChambreId
            FROM Chambres
            ORDER BY Numero
            """;

        var list = new List<Chambre>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(LireChambre(reader));
        }
        return list;
    }

    public async Task<Chambre?> TrouverPremiereDisponibleAsync(
        Guid typeChambreId,
        DateTime arrivee,
        DateTime depart,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT c.Id, c.Numero, c.Etage, c.Statut, c.TypeChambreId
            FROM Chambres c
            WHERE c.TypeChambreId = @typeChambreId
              AND c.Statut <> @horsService
              AND NOT EXISTS (
                  SELECT 1
                  FROM NuitsChambre n
                  WHERE n.ChambreId = c.Id
                    AND n.Date >= @arrivee
                    AND n.Date < @depart
                    AND n.Etat <> @libre
              )
            ORDER BY c.Numero
            LIMIT 1
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@typeChambreId", typeChambreId);
        cmd.Parameters.AddWithValue("@horsService", StatutChambre.HorsService.ToString());
        cmd.Parameters.AddWithValue("@arrivee", arrivee.Date);
        cmd.Parameters.AddWithValue("@depart", depart.Date);
        cmd.Parameters.AddWithValue("@libre", EtatNuit.Libre.ToString());

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireChambre(reader) : null;
    }

    public async Task<int> CompterDisponiblesParTypeAsync(
        Guid typeChambreId,
        DateTime arrivee,
        DateTime depart,
        CancellationToken ct = default)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM Chambres c
            WHERE c.TypeChambreId = @typeChambreId
              AND c.Statut <> @horsService
              AND NOT EXISTS (
                  SELECT 1
                  FROM NuitsChambre n
                  WHERE n.ChambreId = c.Id
                    AND n.Date >= @arrivee
                    AND n.Date < @depart
                    AND n.Etat <> @libre
              )
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@typeChambreId", typeChambreId);
        cmd.Parameters.AddWithValue("@horsService", StatutChambre.HorsService.ToString());
        cmd.Parameters.AddWithValue("@arrivee", arrivee.Date);
        cmd.Parameters.AddWithValue("@depart", depart.Date);
        cmd.Parameters.AddWithValue("@libre", EtatNuit.Libre.ToString());

        var count = await cmd.ExecuteScalarAsync(ct);
        return Convert.ToInt32(count);
    }

    public async Task AjouterAsync(Chambre chambre, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO Chambres (Id, Numero, Etage, Statut, TypeChambreId)
            VALUES (@id, @numero, @etage, @statut, @typeChambreId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", chambre.Id);
        cmd.Parameters.AddWithValue("@numero", chambre.Numero);
        cmd.Parameters.AddWithValue("@etage", chambre.Etage);
        cmd.Parameters.AddWithValue("@statut", chambre.Statut.ToString());
        cmd.Parameters.AddWithValue("@typeChambreId", chambre.TypeChambreId);

        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            throw new NumeroChambreDejaUtiliseException(chambre.Numero);
        }
    }

    public async Task MettreAJourAsync(Chambre chambre, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE Chambres
            SET Numero = @numero,
                Etage = @etage,
                TypeChambreId = @typeChambreId
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", chambre.Id);
        cmd.Parameters.AddWithValue("@numero", chambre.Numero);
        cmd.Parameters.AddWithValue("@etage", chambre.Etage);
        cmd.Parameters.AddWithValue("@typeChambreId", chambre.TypeChambreId);

        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            throw new NumeroChambreDejaUtiliseException(chambre.Numero);
        }
    }

    public async Task MettreAJourStatutAsync(Chambre chambre, CancellationToken ct = default)
    {
        const string sql = "UPDATE Chambres SET Statut = @statut WHERE Id = @id";

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", chambre.Id);
        cmd.Parameters.AddWithValue("@statut", chambre.Statut.ToString());

        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM Chambres WHERE Id = @id";
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == 1451)
        {
            throw new InvalidOperationException(
                "Impossible de supprimer cette chambre car un historique de nuits y est rattaché.");
        }
    }

    private static Chambre LireChambre(MySqlDataReader reader) =>
        Chambre.Reconstituer(
            reader.GetGuid("Id"),
            reader.GetString("Numero"),
            reader.GetInt32("Etage"),
            Enum.Parse<StatutChambre>(reader.GetString("Statut")),
            reader.GetGuid("TypeChambreId"));
}
