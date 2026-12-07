using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Gestion;

public class GestionChambresService
{
    private readonly IChambreRepository _chambres;
    private readonly ITypeChambreRepository _typesChambre;
    private readonly INuitChambreRepository _nuits;

    public GestionChambresService(
        IChambreRepository chambres,
        ITypeChambreRepository typesChambre,
        INuitChambreRepository nuits)
    {
        _chambres = chambres;
        _typesChambre = typesChambre;
        _nuits = nuits;
    }

    public Task<List<Chambre>> ListerAsync(CancellationToken ct = default) =>
        _chambres.ListerToutesAsync(ct);

    public async Task<Chambre> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        await _chambres.ObtenirParIdAsync(id, ct)
        ?? throw new KeyNotFoundException($"Chambre introuvable : {id}.");

    public async Task<Chambre> CreerAsync(
        string numero,
        int etage,
        Guid typeChambreId,
        CancellationToken ct = default)
    {
        _ = await _typesChambre.ObtenirAvecReglesAsync(typeChambreId, ct)
            ?? throw new TypeChambreIntrouvableException(typeChambreId);

        if (await _chambres.ObtenirParNumeroAsync(numero.Trim(), ct) is not null)
            throw new InvalidOperationException($"Une chambre avec le numéro '{numero}' existe déjà.");

        var chambre = new Chambre(numero.Trim(), etage, typeChambreId);
        await _chambres.AjouterAsync(chambre, ct);
        return chambre;
    }

    public async Task ModifierAsync(
        Guid id,
        string numero,
        int etage,
        Guid typeChambreId,
        CancellationToken ct = default)
    {
        var chambre = await ObtenirAsync(id, ct);
        _ = await _typesChambre.ObtenirAvecReglesAsync(typeChambreId, ct)
            ?? throw new TypeChambreIntrouvableException(typeChambreId);

        chambre.Modifier(numero.Trim(), etage, typeChambreId);
        await _chambres.MettreAJourAsync(chambre, ct);
    }

    public async Task MarquerDisponibleAsync(Guid id, CancellationToken ct = default)
    {
        var chambre = await ObtenirAsync(id, ct);
        chambre.MarquerDisponible();
        await _chambres.MettreAJourStatutAsync(chambre, ct);
    }

    public async Task MettreHorsServiceAsync(Guid id, CancellationToken ct = default)
    {
        var chambre = await ObtenirAsync(id, ct);
        chambre.MettreHorsService();
        await _chambres.MettreAJourStatutAsync(chambre, ct);
    }

    public async Task BloquerNuitAsync(Guid chambreId, DateTime date, CancellationToken ct = default)
    {
        var chambre = await ObtenirAsync(chambreId, ct);
        var type = await _typesChambre.ObtenirAvecReglesAsync(chambre.TypeChambreId, ct)
            ?? throw new TypeChambreIntrouvableException(chambre.TypeChambreId);

        var jour = date.Date;
        var existante = (await _nuits.ObtenirParChambreEtPeriodeAsync(chambreId, jour, jour.AddDays(1), ct))
            .FirstOrDefault();

        if (existante is null)
        {
            var nuit = new NuitChambre(jour, type.PrixBase, chambreId);
            nuit.Bloquer();
            await _nuits.AjouterAsync(nuit, ct);
        }
        else
        {
            existante.Bloquer();
            await _nuits.MettreAJourEtatAsync(existante, ct);
        }
    }

    public async Task DebloquerNuitAsync(Guid chambreId, DateTime date, CancellationToken ct = default)
    {
        var jour = date.Date;
        var nuit = (await _nuits.ObtenirParChambreEtPeriodeAsync(chambreId, jour, jour.AddDays(1), ct))
            .FirstOrDefault()
            ?? throw new KeyNotFoundException($"Aucune nuit trouvée pour la chambre {chambreId} le {jour:yyyy-MM-dd}.");

        nuit.Debloquer();
        await _nuits.MettreAJourEtatAsync(nuit, ct);
    }

    public Task SupprimerAsync(Guid id, CancellationToken ct = default) =>
        _chambres.SupprimerAsync(id, ct);
}
