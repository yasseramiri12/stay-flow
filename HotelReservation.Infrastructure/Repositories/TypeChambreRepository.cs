using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using MySqlConnector;

namespace HotelReservation.Infrastructure.Repositories;

public sealed class TypeChambreRepository : ITypeChambreRepository
{
    private readonly MySqlConnectionContext _context;

    public TypeChambreRepository(MySqlConnectionContext context)
    {
        _context = context;
    }

    public async Task<TypeChambre?> ObtenirAvecReglesAsync(Guid id, CancellationToken ct = default)
    {
        const string sqlType = """
            SELECT Id, Nom, Description, Capacite, PrixBase, Equipements
            FROM TypesChambre
            WHERE Id = @id
            """;

        TypeRow? row = null;
        await using (var cmd = await _context.CreateCommandAsync(sqlType, ct))
        {
            cmd.Parameters.AddWithValue("@id", id);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                row = new TypeRow(
                    reader.GetGuid("Id"),
                    reader.GetString("Nom"),
                    reader.GetString("Description"),
                    reader.GetInt32("Capacite"),
                    reader.GetDecimal("PrixBase"),
                    reader.GetString("Equipements"));
            }
        }

        if (row is null)
            return null;

        var regles = await ChargerReglesAsync(row.Value.Id, ct);
        var images = await ChargerImagesAsync(row.Value.Id, ct);

        return TypeChambre.Reconstituer(
            row.Value.Id, row.Value.Nom, row.Value.Description,
            row.Value.Capacite, row.Value.PrixBase, row.Value.Equipements,
            regles, images);
    }

    public async Task<List<TypeChambre>> ListerAvecReglesEtImagesAsync(CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Nom, Description, Capacite, PrixBase, Equipements
            FROM TypesChambre
            ORDER BY PrixBase, Nom
            """;

        var rows = new List<TypeRow>();
        await using (var cmd = await _context.CreateCommandAsync(sql, ct))
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                rows.Add(new TypeRow(
                    reader.GetGuid("Id"),
                    reader.GetString("Nom"),
                    reader.GetString("Description"),
                    reader.GetInt32("Capacite"),
                    reader.GetDecimal("PrixBase"),
                    reader.GetString("Equipements")));
            }
        }

        var regles = await ChargerToutesReglesAsync(ct);
        var images = await ChargerToutesImagesAsync(ct);

        return rows.Select(r => TypeChambre.Reconstituer(
            r.Id, r.Nom, r.Description, r.Capacite, r.PrixBase, r.Equipements,
            regles.Where(x => x.TypeChambreId == r.Id),
            images.Where(x => x.TypeChambreId == r.Id))).ToList();
    }

    public async Task AjouterAsync(TypeChambre type, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO TypesChambre (Id, Nom, Description, Capacite, PrixBase, Equipements)
            VALUES (@id, @nom, @description, @capacite, @prixBase, @equipements)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", type.Id);
        cmd.Parameters.AddWithValue("@nom", type.Nom);
        cmd.Parameters.AddWithValue("@description", type.Description);
        cmd.Parameters.AddWithValue("@capacite", type.Capacite);
        cmd.Parameters.AddWithValue("@prixBase", type.PrixBase);
        cmd.Parameters.AddWithValue("@equipements", type.Equipements);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MettreAJourAsync(TypeChambre type, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE TypesChambre
            SET Nom = @nom,
                Description = @description,
                Capacite = @capacite,
                PrixBase = @prixBase,
                Equipements = @equipements
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", type.Id);
        cmd.Parameters.AddWithValue("@nom", type.Nom);
        cmd.Parameters.AddWithValue("@description", type.Description);
        cmd.Parameters.AddWithValue("@capacite", type.Capacite);
        cmd.Parameters.AddWithValue("@prixBase", type.PrixBase);
        cmd.Parameters.AddWithValue("@equipements", type.Equipements);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SupprimerAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM TypesChambre WHERE Id = @id";
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (MySqlException ex) when (ex.Number == 1451)
        {
            throw new InvalidOperationException(
                "Impossible de supprimer ce type de chambre car des chambres y sont rattachées.");
        }
    }

    public async Task<RegleTarifaire?> ObtenirRegleParIdAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = """
            SELECT Id, Nom, Type, Coefficient, DateDebut, DateFin, TypeChambreId
            FROM ReglesTarifaires
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
            return null;

        return RegleTarifaire.Reconstituer(
            reader.GetGuid("Id"),
            reader.GetString("Nom"),
            Enum.Parse<TypeRegle>(reader.GetString("Type")),
            reader.GetDecimal("Coefficient"),
            reader.GetDateTime("DateDebut"),
            reader.GetDateTime("DateFin"),
            reader.GetGuid("TypeChambreId"));
    }

    public async Task AjouterRegleAsync(RegleTarifaire regle, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO ReglesTarifaires (Id, Nom, Type, Coefficient, DateDebut, DateFin, TypeChambreId)
            VALUES (@id, @nom, @type, @coefficient, @dateDebut, @dateFin, @typeChambreId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", regle.Id);
        cmd.Parameters.AddWithValue("@nom", regle.Nom);
        cmd.Parameters.AddWithValue("@type", regle.Type.ToString());
        cmd.Parameters.AddWithValue("@coefficient", regle.Coefficient);
        cmd.Parameters.AddWithValue("@dateDebut", regle.DateDebut);
        cmd.Parameters.AddWithValue("@dateFin", regle.DateFin);
        cmd.Parameters.AddWithValue("@typeChambreId", regle.TypeChambreId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MettreAJourRegleAsync(RegleTarifaire regle, CancellationToken ct = default)
    {
        const string sql = """
            UPDATE ReglesTarifaires
            SET Nom = @nom,
                Type = @type,
                Coefficient = @coefficient,
                DateDebut = @dateDebut,
                DateFin = @dateFin
            WHERE Id = @id
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", regle.Id);
        cmd.Parameters.AddWithValue("@nom", regle.Nom);
        cmd.Parameters.AddWithValue("@type", regle.Type.ToString());
        cmd.Parameters.AddWithValue("@coefficient", regle.Coefficient);
        cmd.Parameters.AddWithValue("@dateDebut", regle.DateDebut);
        cmd.Parameters.AddWithValue("@dateFin", regle.DateFin);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SupprimerRegleAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM ReglesTarifaires WHERE Id = @id";
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task AjouterImageAsync(ImageChambre image, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO ImagesChambre (Id, Url, Ordre, TypeChambreId)
            VALUES (@id, @url, @ordre, @typeChambreId)
            """;

        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", image.Id);
        cmd.Parameters.AddWithValue("@url", image.Url);
        cmd.Parameters.AddWithValue("@ordre", image.Ordre);
        cmd.Parameters.AddWithValue("@typeChambreId", image.TypeChambreId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SupprimerImageAsync(Guid id, CancellationToken ct = default)
    {
        const string sql = "DELETE FROM ImagesChambre WHERE Id = @id";
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task<List<RegleTarifaire>> ChargerReglesAsync(Guid typeId, CancellationToken ct)
    {
        const string sql = """
            SELECT Id, Nom, Type, Coefficient, DateDebut, DateFin, TypeChambreId
            FROM ReglesTarifaires
            WHERE TypeChambreId = @typeId
            """;

        var list = new List<RegleTarifaire>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@typeId", typeId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(RegleTarifaire.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetString("Nom"),
                Enum.Parse<TypeRegle>(reader.GetString("Type")),
                reader.GetDecimal("Coefficient"),
                reader.GetDateTime("DateDebut"),
                reader.GetDateTime("DateFin"),
                reader.GetGuid("TypeChambreId")));
        }
        return list;
    }

    private async Task<List<RegleTarifaire>> ChargerToutesReglesAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT Id, Nom, Type, Coefficient, DateDebut, DateFin, TypeChambreId
            FROM ReglesTarifaires
            """;

        var list = new List<RegleTarifaire>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(RegleTarifaire.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetString("Nom"),
                Enum.Parse<TypeRegle>(reader.GetString("Type")),
                reader.GetDecimal("Coefficient"),
                reader.GetDateTime("DateDebut"),
                reader.GetDateTime("DateFin"),
                reader.GetGuid("TypeChambreId")));
        }
        return list;
    }

    private async Task<List<ImageChambre>> ChargerImagesAsync(Guid typeId, CancellationToken ct)
    {
        const string sql = """
            SELECT Id, Url, Ordre, TypeChambreId
            FROM ImagesChambre
            WHERE TypeChambreId = @typeId
            ORDER BY Ordre
            """;

        var list = new List<ImageChambre>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        cmd.Parameters.AddWithValue("@typeId", typeId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(ImageChambre.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetString("Url"),
                reader.GetInt32("Ordre"),
                reader.GetGuid("TypeChambreId")));
        }
        return list;
    }

    private async Task<List<ImageChambre>> ChargerToutesImagesAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT Id, Url, Ordre, TypeChambreId
            FROM ImagesChambre
            ORDER BY Ordre
            """;

        var list = new List<ImageChambre>();
        await using var cmd = await _context.CreateCommandAsync(sql, ct);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            list.Add(ImageChambre.Reconstituer(
                reader.GetGuid("Id"),
                reader.GetString("Url"),
                reader.GetInt32("Ordre"),
                reader.GetGuid("TypeChambreId")));
        }
        return list;
    }

    private readonly record struct TypeRow(
        Guid Id,
        string Nom,
        string Description,
        int Capacite,
        decimal PrixBase,
        string Equipements);
}
