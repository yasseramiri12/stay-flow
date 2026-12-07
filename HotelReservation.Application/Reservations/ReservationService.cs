using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Application.Tarification;
using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Reservations;

public class ReservationService
{
    private readonly IClientRepository _clients;
    private readonly ITypeChambreRepository _typesChambre;
    private readonly IChambreRepository _chambres;
    private readonly INuitChambreRepository _nuits;
    private readonly IReservationRepository _reservations;
    private readonly IEmailOutboxRepository _emails;
    private readonly IUnitOfWork _unitOfWork;
    private readonly MoteurTarification _moteur;

    public ReservationService(
        IClientRepository clients,
        ITypeChambreRepository typesChambre,
        IChambreRepository chambres,
        INuitChambreRepository nuits,
        IReservationRepository reservations,
        IEmailOutboxRepository emails,
        IUnitOfWork unitOfWork,
        MoteurTarification moteur)
    {
        _clients = clients;
        _typesChambre = typesChambre;
        _chambres = chambres;
        _nuits = nuits;
        _reservations = reservations;
        _emails = emails;
        _unitOfWork = unitOfWork;
        _moteur = moteur;
    }

    public async Task<ReservationResultat> ReserverAsync(
        ReserverRequest request, CancellationToken ct = default)
    {
        var arrivee = request.DateArrivee.Date;
        var depart = request.DateDepart.Date;

        if (depart <= arrivee)
            throw new ArgumentException("La date de départ doit être après la date d'arrivée.");
        if (request.NbPersonnes <= 0)
            throw new ArgumentException("Le nombre de personnes doit être supérieur à zéro.");
        if (arrivee < DateTime.UtcNow.Date)
            throw new ArgumentException("La date d'arrivée ne peut pas être dans le passé.");

        var client = await _clients.ObtenirParIdAsync(request.ClientId, ct)
            ?? throw new ClientIntrouvableException(request.ClientId);

        var type = await _typesChambre.ObtenirAvecReglesAsync(request.TypeChambreId, ct)
            ?? throw new TypeChambreIntrouvableException(request.TypeChambreId);

        if (request.NbPersonnes > type.Capacite)
            throw new CapaciteDepasseeException(request.NbPersonnes, type.Capacite);

        await _unitOfWork.BeginTransactionAsync(ct);
        try
        {
            var chambre = await _chambres.TrouverPremiereDisponibleAsync(type.Id, arrivee, depart, ct)
                ?? throw new AucuneDisponibiliteException();

            var maintenant = DateTime.UtcNow;
            var prixParNuit = new Dictionary<DateTime, decimal>();
            for (var nuit = arrivee; nuit < depart; nuit = nuit.AddDays(1))
            {
                prixParNuit[nuit] = _moteur.CalculerPrixNuit(
                    type, nuit, maintenant, client.PointsFidelite);
            }
            var total = prixParNuit.Values.Sum();

            var reservation = new Reservation(
                client.Id, arrivee, depart, request.NbPersonnes, total);
            await _reservations.AjouterAsync(reservation, ct);

            var nuitsExistantes = await _nuits.ObtenirParChambreEtPeriodeAsync(chambre.Id, arrivee, depart, ct);

            foreach (var (date, prix) in prixParNuit)
            {
                var nuit = nuitsExistantes.FirstOrDefault(n => n.Date == date);
                if (nuit is null)
                {
                    nuit = new NuitChambre(date, prix, chambre.Id);
                    nuit.Reserver(reservation.Id, prix);
                    await _nuits.AjouterAsync(nuit, ct);
                }
                else
                {
                    nuit.Reserver(reservation.Id, prix);
                    if (!await _nuits.ReserverExistanteAsync(nuit, ct))
                        throw new AucuneDisponibiliteException();
                }
            }

            if (!string.IsNullOrWhiteSpace(client.Email))
            {
                var email = new EmailOutbox(
                    client.Email,
                    $"Réservation {reservation.Reference} enregistrée",
                    $"Bonjour {client.Prenom}, votre réservation {reservation.Reference} du {arrivee:dd/MM/yyyy} au {depart:dd/MM/yyyy} (chambre {chambre.Numero}, total {total:0.00}) est enregistrée en attente de confirmation.",
                    reservation.Id);
                await _emails.AjouterAsync(email, ct);
            }

            await _unitOfWork.CommitAsync(ct);

            return new ReservationResultat(
                reservation.Id, reservation.Reference, total, chambre.Numero);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }
    }
}
