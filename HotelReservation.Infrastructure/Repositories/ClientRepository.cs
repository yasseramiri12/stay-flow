using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class ClientRepository : IClientRepository
{
    private const int MySqlDuplicateKeyError = 1062;
    private readonly MySqlConnectionContext _context;

    public ClientRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<Client?> ObtenirParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.MotDePasseHash, u.EstActif,
                   c.Nom, c.Prenom, c.Telephone, c.Pays, c.PointsFidelite
            FROM Clients c
            INNER JOIN Utilisateurs u ON u.Id = c.Id
            WHERE c.Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireClient(reader) : null;
    }

    public async Task<Client?> ObtenirParEmailAsync(string email, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.MotDePasseHash, u.EstActif,
                   c.Nom, c.Prenom, c.Telephone, c.Pays, c.PointsFidelite
            FROM Clients c
            INNER JOIN Utilisateurs u ON u.Id = c.Id
            WHERE u.Email = @email
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@email", email);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireClient(reader) : null;
    }

    public async Task<List<Client>> ListerTousAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.MotDePasseHash, u.EstActif,
                   c.Nom, c.Prenom, c.Telephone, c.Pays, c.PointsFidelite
            FROM Clients c
            INNER JOIN Utilisateurs u ON u.Id = c.Id
            ORDER BY c.Nom, c.Prenom
            """;

        var list = new List<Client>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(LireClient(reader));
        }
        return list;
    }

    public async Task AjouterAsync(Client client, CancellationToken ct = default)
    {
        var ownsTx = !_context.HasActiveTransaction;
        if (ownsTx) await _context.BeginTransactionAsync(ct);

        try
        {
            const string sqlUser = """
                INSERT INTO Utilisateurs (Id, Email, MotDePasseHash, EstActif)
                VALUES (@id, @email, @hash, @estActif)
                """;
            await using (var cmdUser = await _context.CreateCommandAsync(sqlUser, ct))
            {
                cmdUser.Parameters.AddWithValue("@id", client.Id);
                cmdUser.Parameters.AddWithValue("@email", client.Email);
                cmdUser.Parameters.AddWithValue("@hash", client.MotDePasseHash);
                cmdUser.Parameters.AddWithValue("@estActif", client.EstActif);
                await cmdUser.ExecuteNonQueryAsync(ct);
            }

            const string sqlClient = """
                INSERT INTO Clients (Id, Nom, Prenom, Telephone, Pays, PointsFidelite)
                VALUES (@id, @nom, @prenom, @telephone, @pays, @points)
                """;
            await using (var cmdClient = await _context.CreateCommandAsync(sqlClient, ct))
            {
                cmdClient.Parameters.AddWithValue("@id", client.Id);
                cmdClient.Parameters.AddWithValue("@nom", client.Nom);
                cmdClient.Parameters.AddWithValue("@prenom", client.Prenom);
                cmdClient.Parameters.AddWithValue("@telephone", client.Telephone);
                cmdClient.Parameters.AddWithValue("@pays", client.Pays);
                cmdClient.Parameters.AddWithValue("@points", client.PointsFidelite);
                await cmdClient.ExecuteNonQueryAsync(ct);
            }

            if (ownsTx) await _context.CommitAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw new EmailDejaUtiliseException(client.Email);
        }
        catch
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw;
        }
    }

    public async Task MettreAJourAsync(Client client, CancellationToken ct = default)
    {
        var ownsTx = !_context.HasActiveTransaction;
        if (ownsTx) await _context.BeginTransactionAsync(ct);

        try
        {
            const string sqlUser = """
                UPDATE Utilisateurs
                SET Email = @email,
                    MotDePasseHash = @hash,
                    EstActif = @estActif
                WHERE Id = @id
                """;
            await using (var cmdUser = await _context.CreateCommandAsync(sqlUser, ct))
            {
                cmdUser.Parameters.AddWithValue("@id", client.Id);
                cmdUser.Parameters.AddWithValue("@email", client.Email);
                cmdUser.Parameters.AddWithValue("@hash", client.MotDePasseHash);
                cmdUser.Parameters.AddWithValue("@estActif", client.EstActif);
                await cmdUser.ExecuteNonQueryAsync(ct);
            }

            const string sqlClient = """
                UPDATE Clients
                SET Nom = @nom,
                    Prenom = @prenom,
                    Telephone = @telephone,
                    Pays = @pays,
                    PointsFidelite = @points
                WHERE Id = @id
                """;
            await using (var cmdClient = await _context.CreateCommandAsync(sqlClient, ct))
            {
                cmdClient.Parameters.AddWithValue("@id", client.Id);
                cmdClient.Parameters.AddWithValue("@nom", client.Nom);
                cmdClient.Parameters.AddWithValue("@prenom", client.Prenom);
                cmdClient.Parameters.AddWithValue("@telephone", client.Telephone);
                cmdClient.Parameters.AddWithValue("@pays", client.Pays);
                cmdClient.Parameters.AddWithValue("@points", client.PointsFidelite);
                await cmdClient.ExecuteNonQueryAsync(ct);
            }

            if (ownsTx) await _context.CommitAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw new EmailDejaUtiliseException(client.Email);
        }
        catch
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw;
        }
    }

    private static Client LireClient(MySqlDataReader reader) =>
        Client.Reconstituer(
            reader.GetGuid("Id"),
            reader.GetString("Email"),
            reader.GetString("MotDePasseHash"),
            reader.GetBoolean("EstActif"),
            reader.GetString("Nom"),
            reader.GetString("Prenom"),
            reader.GetString("Telephone"),
            reader.GetString("Pays"),
            reader.GetInt32("PointsFidelite"));
}
