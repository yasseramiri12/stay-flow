using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Abstractions;

public interface ITypeChambreRepository
{
    Task<TypeChambre?> ObtenirAvecReglesAsync(Guid id, CancellationToken ct = default);
    Task<List<TypeChambre>> ListerAvecReglesEtImagesAsync(CancellationToken ct = default);
    Task AjouterAsync(TypeChambre type, CancellationToken ct = default);
    Task MettreAJourAsync(TypeChambre type, CancellationToken ct = default);
    Task SupprimerAsync(Guid id, CancellationToken ct = default);

    Task<RegleTarifaire?> ObtenirRegleParIdAsync(Guid id, CancellationToken ct = default);
    Task AjouterRegleAsync(RegleTarifaire regle, CancellationToken ct = default);
    Task MettreAJourRegleAsync(RegleTarifaire regle, CancellationToken ct = default);
    Task SupprimerRegleAsync(Guid id, CancellationToken ct = default);

    Task AjouterImageAsync(ImageChambre image, CancellationToken ct = default);
    Task SupprimerImageAsync(Guid id, CancellationToken ct = default);
}
