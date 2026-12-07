using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class EmployeRepository : IEmployeRepository
{
    private const int MySqlDuplicateKeyError = 1062;
    private readonly MySqlConnectionContext _context;

    public EmployeRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<Employe?> ObtenirParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.MotDePasseHash, u.EstActif,
                   e.Poste, e.Role, e.DateEmbauche
            FROM Employes e
            INNER JOIN Utilisateurs u ON u.Id = e.Id
            WHERE e.Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireEmploye(reader) : null;
    }

    public async Task<Employe?> ObtenirParEmailAsync(string email, CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.MotDePasseHash, u.EstActif,
                   e.Poste, e.Role, e.DateEmbauche
            FROM Employes e
            INNER JOIN Utilisateurs u ON u.Id = e.Id
            WHERE u.Email = @email
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@email", email);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? LireEmploye(reader) : null;
    }

    public async Task<List<Employe>> ListerTousAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.MotDePasseHash, u.EstActif,
                   e.Poste, e.Role, e.DateEmbauche
            FROM Employes e
            INNER JOIN Utilisateurs u ON u.Id = e.Id
            ORDER BY e.Poste, u.Email
            """;

        var list = new List<Employe>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(LireEmploye(reader));
        }
        return list;
    }

    public async Task AjouterAsync(Employe employe, CancellationToken ct = default)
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
                cmdUser.Parameters.AddWithValue("@id", employe.Id);
                cmdUser.Parameters.AddWithValue("@email", employe.Email);
                cmdUser.Parameters.AddWithValue("@hash", employe.MotDePasseHash);
                cmdUser.Parameters.AddWithValue("@estActif", employe.EstActif);
                await cmdUser.ExecuteNonQueryAsync(ct);
            }

            const string sqlEmp = """
                INSERT INTO Employes (Id, Poste, Role, DateEmbauche)
                VALUES (@id, @poste, @role, @dateEmbauche)
                """;
            await using (var cmdEmp = await _context.CreateCommandAsync(sqlEmp, ct))
            {
                cmdEmp.Parameters.AddWithValue("@id", employe.Id);
                cmdEmp.Parameters.AddWithValue("@poste", employe.Poste);
                cmdEmp.Parameters.AddWithValue("@role", employe.Role.ToString());
                cmdEmp.Parameters.AddWithValue("@dateEmbauche", employe.DateEmbauche);
                await cmdEmp.ExecuteNonQueryAsync(ct);
            }

            if (ownsTx) await _context.CommitAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw new EmailDejaUtiliseException(employe.Email);
        }
        catch
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw;
        }
    }

    public async Task MettreAJourAsync(Employe employe, CancellationToken ct = default)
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
                cmdUser.Parameters.AddWithValue("@id", employe.Id);
                cmdUser.Parameters.AddWithValue("@email", employe.Email);
                cmdUser.Parameters.AddWithValue("@hash", employe.MotDePasseHash);
                cmdUser.Parameters.AddWithValue("@estActif", employe.EstActif);
                await cmdUser.ExecuteNonQueryAsync(ct);
            }

            const string sqlEmp = """
                UPDATE Employes
                SET Poste = @poste,
                    Role = @role,
                    DateEmbauche = @dateEmbauche
                WHERE Id = @id
                """;
            await using (var cmdEmp = await _context.CreateCommandAsync(sqlEmp, ct))
            {
                cmdEmp.Parameters.AddWithValue("@id", employe.Id);
                cmdEmp.Parameters.AddWithValue("@poste", employe.Poste);
                cmdEmp.Parameters.AddWithValue("@role", employe.Role.ToString());
                cmdEmp.Parameters.AddWithValue("@dateEmbauche", employe.DateEmbauche);
                await cmdEmp.ExecuteNonQueryAsync(ct);
            }

            if (ownsTx) await _context.CommitAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == MySqlDuplicateKeyError)
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw new EmailDejaUtiliseException(employe.Email);
        }
        catch
        {
            if (ownsTx) await _context.RollbackAsync(ct);
            throw;
        }
    }

    private static Employe LireEmploye(MySqlDataReader reader) =>
        Employe.Reconstituer(
            reader.GetGuid("Id"),
            reader.GetString("Email"),
            reader.GetString("MotDePasseHash"),
            reader.GetBoolean("EstActif"),
            reader.GetString("Poste"),
            Enum.Parse<RoleEmploye>(reader.GetString("Role")),
            reader.GetDateTime("DateEmbauche"));
}
