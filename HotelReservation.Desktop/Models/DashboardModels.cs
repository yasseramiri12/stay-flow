namespace HotelReservation.Desktop.Models;

public sealed record DashboardDto(
    int ChambresTotales,
    int ChambresDisponibles,
    int ChambresOccupees,
    int ChambresNettoyage,
    int ChambresHorsService,
    decimal TauxOccupationPourcent,
    decimal ChiffreAffairesValide,
    int ArriveesAujourdhui,
    int AlertesNonLues);

public sealed record ReservationResumeDto(
    Guid Id,
    string Reference,
    DateTime DateArrivee,
    DateTime DateDepart,
    int NbPersonnes,
    string Statut,
    decimal MontantTotal,
    decimal SoldeRestant,
    Guid ClientId);

public sealed record AlerteDto(
    Guid Id,
    string Type,
    string Message,
    string Severite,
    bool EstLue,
    DateTime DateCreation,
    Guid ReservationId);

public sealed record DashboardSnapshot(
    DashboardDto Indicateurs,
    IReadOnlyList<ReservationResumeDto> Arrivees,
    IReadOnlyList<ReservationResumeDto> Departs,
    IReadOnlyList<AlerteDto> Alertes);

public sealed record ReservationDetailDto(
    Guid Id, string Reference, DateTime DateArrivee, DateTime DateDepart, int NbPersonnes,
    string Statut, decimal MontantTotal, decimal SoldeRestant, Guid ClientId, Guid? EmployeId,
    IReadOnlyList<NuitReservationDto> Nuits, IReadOnlyList<PaiementDto> Paiements);
public sealed record NuitReservationDto(Guid Id, DateTime Date, string Etat, decimal PrixApplique, Guid ChambreId, string? NumeroChambre);
public sealed record PaiementDto(Guid Id, decimal Montant, string ModePaiement, string Statut, DateTime DatePaiement);
public sealed record DisponibiliteTypeDto(Guid TypeChambreId, string Nom, string Description, int Capacite, decimal PrixBase, string Equipements, int NbChambresDisponibles, decimal PrixEstimeSejour, IReadOnlyList<string> Images);
public sealed record InscriptionClientRequest(string Nom, string Prenom, string Email, string MotDePasse, string Telephone, string Pays);
public sealed record ReserverRequest(Guid ClientId, Guid TypeChambreId, DateTime DateArrivee, DateTime DateDepart, int NbPersonnes);
public sealed record ReservationResultat(Guid ReservationId, string Reference, decimal MontantTotal, string NumeroChambre);
public sealed record PaiementListeDto(Guid Id, Guid ReservationId, string ReservationReference, decimal Montant, string ModePaiement, string Statut, DateTime DatePaiement);
public sealed record PaiementRequest(decimal Montant, string Mode);
public sealed record CheckInQrRequest(string JetonQr);
public sealed record CheckInQrResult(Guid ReservationId);
public sealed record ChambreDto(Guid Id, string Numero, int Etage, string Statut, Guid TypeChambreId);
public sealed record PlanningChambreDto(Guid ChambreId, string Numero, int Etage, string Statut, Guid TypeChambreId, IReadOnlyList<PlanningNuitDto> Nuits);
public sealed record PlanningNuitDto(Guid Id, DateTime Date, string Etat, decimal PrixApplique, Guid ChambreId, Guid? ReservationId);
