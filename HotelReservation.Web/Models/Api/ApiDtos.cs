using HotelReservation.Domain.Enum;

namespace HotelReservation.Web.Models.Api;

public record AuthLoginRequest(string Email, string MotDePasse);
public record AuthLoginResponse(string Token, string Role, DateTime ExpireLeUtc, Guid UtilisateurId, string Email, string NomComplet);

public record TypeChambreDto(
    Guid Id,
    string Nom,
    string Description,
    int Capacite,
    decimal PrixBase,
    string Equipements,
    IReadOnlyList<string> Images);

public record ReservationDetailDto(
    Guid Id,
    string Reference,
    DateTime DateArrivee,
    DateTime DateDepart,
    int NbPersonnes,
    StatutReservation Statut,
    decimal MontantTotal,
    decimal SoldeRestant,
    Guid ClientId,
    Guid? EmployeId,
    IReadOnlyList<NuitReservationDto> Nuits,
    IReadOnlyList<PaiementDto> Paiements);

public record NuitReservationDto(
    Guid Id,
    DateTime Date,
    EtatNuit Etat,
    decimal PrixApplique,
    Guid ChambreId,
    string? NumeroChambre);

public record PaiementDto(
    Guid Id,
    decimal Montant,
    ModePaiement ModePaiement,
    StatutPaiement Statut,
    DateTime DatePaiement);

public record EnregistrerPaiementRequest(decimal Montant, ModePaiement Mode);
public record PaiementResultatDto(decimal SoldeRestant);

public record CheckInQrRequest(string JetonQr);

public record AlerteDto(
    Guid Id,
    TypeAlerte Type,
    string Message,
    Severite Severite,
    bool EstLue,
    DateTime DateCreation,
    Guid ReservationId);

public record CreerTypeChambreRequest(string Nom, string Description, int Capacite, decimal PrixBase, string Equipements);
public record ModifierTypeChambreRequest(string Nom, string Description, int Capacite, decimal PrixBase, string Equipements);

public record CreerRegleTarifaireRequest(string Nom, TypeRegle Type, decimal Coefficient, DateTime DateDebut, DateTime DateFin);
public record ModifierRegleTarifaireRequest(string Nom, TypeRegle Type, decimal Coefficient, DateTime DateDebut, DateTime DateFin);
public record RegleTarifaireDto(Guid Id, string Nom, TypeRegle Type, decimal Coefficient, DateTime DateDebut, DateTime DateFin, Guid TypeChambreId);

public record CreerChambreRequest(string Numero, int Etage, Guid TypeChambreId);
public record ModifierChambreRequest(string Numero, int Etage, Guid TypeChambreId);
public record ChambreDto(Guid Id, string Numero, int Etage, StatutChambre Statut, Guid TypeChambreId);
public record NuitActionRequest(DateTime Date);

public record PlanningNuitDto(Guid Id, DateTime Date, EtatNuit Etat, decimal PrixApplique, Guid ChambreId, Guid? ReservationId);
public record PlanningChambreDto(Guid ChambreId, string Numero, int Etage, StatutChambre Statut, Guid TypeChambreId, IReadOnlyList<PlanningNuitDto> Nuits);
public record PaiementListeDto(Guid Id, Guid ReservationId, string ReservationReference, decimal Montant, ModePaiement ModePaiement, StatutPaiement Statut, DateTime DatePaiement);

public record ClientDto(Guid Id, string Email, bool EstActif, string Nom, string Prenom, string Telephone, string Pays, int PointsFidelite);
public record ModifierClientRequest(string Nom, string Prenom, string Telephone, string Pays);
public record AjouterPointsRequest(int Points);

public record EmployeDto(Guid Id, string Email, bool EstActif, string Poste, RoleEmploye Role, DateTime DateEmbauche);
public record CreerEmployeRequest(string Poste, RoleEmploye Role, DateTime DateEmbauche, string Email, string MotDePasse);
public record ModifierEmployeRequest(string Poste, RoleEmploye Role);
