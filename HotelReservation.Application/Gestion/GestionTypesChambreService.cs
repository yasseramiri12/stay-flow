using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Gestion;

public class GestionTypesChambreService
{
    private readonly ITypeChambreRepository _typesChambre;

    public GestionTypesChambreService(ITypeChambreRepository typesChambre)
    {
        _typesChambre = typesChambre;
    }

    public Task<List<TypeChambre>> ListerAsync(CancellationToken ct = default) =>
        _typesChambre.ListerAvecReglesEtImagesAsync(ct);

    public async Task<TypeChambre> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        await _typesChambre.ObtenirAvecReglesAsync(id, ct)
        ?? throw new TypeChambreIntrouvableException(id);

    public async Task<TypeChambre> CreerAsync(
        string nom,
        string description,
        int capacite,
        decimal prixBase,
        string equipements,
        CancellationToken ct = default)
    {
        var type = new TypeChambre(nom, description, capacite, prixBase, equipements);
        await _typesChambre.AjouterAsync(type, ct);
        return type;
    }

    public async Task ModifierAsync(
        Guid id,
        string nom,
        string description,
        int capacite,
        decimal prixBase,
        string equipements,
        CancellationToken ct = default)
    {
        var type = await ObtenirAsync(id, ct);
        type.Modifier(nom, description, capacite, prixBase, equipements);
        await _typesChambre.MettreAJourAsync(type, ct);
    }

    public Task SupprimerAsync(Guid id, CancellationToken ct = default) =>
        _typesChambre.SupprimerAsync(id, ct);

    public async Task<RegleTarifaire> AjouterRegleAsync(
        Guid typeChambreId,
        string nom,
        TypeRegle typeRegle,
        decimal coefficient,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken ct = default)
    {
        _ = await ObtenirAsync(typeChambreId, ct);
        var regle = new RegleTarifaire(nom, typeRegle, coefficient, dateDebut, dateFin, typeChambreId);
        await _typesChambre.AjouterRegleAsync(regle, ct);
        return regle;
    }

    public async Task ModifierRegleAsync(
        Guid regleId,
        string nom,
        TypeRegle typeRegle,
        decimal coefficient,
        DateTime dateDebut,
        DateTime dateFin,
        CancellationToken ct = default)
    {
        var regle = await _typesChambre.ObtenirRegleParIdAsync(regleId, ct)
            ?? throw new KeyNotFoundException($"Règle tarifaire introuvable : {regleId}.");

        regle.Modifier(nom, typeRegle, coefficient, dateDebut, dateFin);
        await _typesChambre.MettreAJourRegleAsync(regle, ct);
    }

    public Task SupprimerRegleAsync(Guid regleId, CancellationToken ct = default) =>
        _typesChambre.SupprimerRegleAsync(regleId, ct);

    public async Task<ImageChambre> AjouterImageAsync(
        Guid typeChambreId,
        string url,
        int ordre,
        CancellationToken ct = default)
    {
        _ = await ObtenirAsync(typeChambreId, ct);
        var image = new ImageChambre(url, ordre, typeChambreId);
        await _typesChambre.AjouterImageAsync(image, ct);
        return image;
    }

    public Task SupprimerImageAsync(Guid imageId, CancellationToken ct = default) =>
        _typesChambre.SupprimerImageAsync(imageId, ct);
}
