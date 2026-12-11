using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Alertes;
using HotelReservation.Application.Auth;
using HotelReservation.Application.Exceptions;
using HotelReservation.Application.Gestion;
using HotelReservation.Application.Notifications;
using HotelReservation.Application.Paiements;
using HotelReservation.Application.Queries;
using HotelReservation.Application.Reservations;
using HotelReservation.Application.Tarification;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;
using HotelReservation.Infrastructure.Data;
using HotelReservation.Infrastructure.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace HotelReservation.Tests.Infrastructure;

public sealed class FakeHotelStore :
    IUnitOfWork,
    IClientRepository,
    IEmployeRepository,
    ITypeChambreRepository,
    IChambreRepository,
    INuitChambreRepository,
    IReservationRepository,
    IPaiementRepository,
    IEmailOutboxRepository,
    IAlerteRepository,
    IEmailSender
{
    public List<Client> Clients { get; } = new();
    public List<Employe> Employes { get; } = new();
    public List<TypeChambre> TypesChambre { get; } = new();
    public List<Chambre> Chambres { get; } = new();
    public List<NuitChambre> NuitsChambre { get; } = new();
    public List<Reservation> Reservations { get; } = new();
    public List<Paiement> Paiements { get; } = new();
    public List<EmailOutbox> Emails { get; } = new();
    public List<Alerte> Alertes { get; } = new();
    public List<(string Destinataire, string Sujet, string Corps)> SentEmails { get; } = new();

    public bool SimulerEchecEmail { get; set; }
    public IPasswordHasher Hasher { get; } = new Pbkdf2PasswordHasher();
    public IJetonQrService QrService { get; } = new HmacJetonQrService("Test-HMAC-Secret-Key-1234567890");

    public ReservationService CreerReservationService() =>
        new(this, this, this, this, this, this, this, new MoteurTarification());

    public SejourService CreerSejourService() =>
        new(this, this, this, this, this, QrService, this);

    public PaiementService CreerPaiementService() =>
        new(this, this, this);

    public BonReservationService CreerBonReservationService() =>
        new(this, this);

    public AuthService CreerAuthService() =>
        new(this, this, Hasher);

    public EmailOutboxService CreerEmailOutboxService() =>
        new(this, this);

    public AlerteService CreerAlerteService() =>
        new(this, this, this);

    public HotelQueryService CreerHotelQueryService() =>
        new(this, this, this, this, this, new MoteurTarification());

    public GestionTypesChambreService CreerGestionTypesChambreService() => new(this);
    public GestionChambresService CreerGestionChambresService() => new(this, this, this);
    public GestionClientsService CreerGestionClientsService() => new(this);
    public GestionEmployesService CreerGestionEmployesService() => new(this, this, Hasher);
    public ImportExportService CreerImportExportService() => new(this, this, this);
    public DatabaseSeeder CreerSeeder(AdminBootstrapOptions? options = null) =>
        new(this, this, this, Hasher, options ?? new AdminBootstrapOptions(), NullLogger<DatabaseSeeder>.Instance);

    public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task CommitAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;

    // IClientRepository
    Task<Client?> IClientRepository.ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Clients.FirstOrDefault(c => c.Id == id));

    Task<Client?> IClientRepository.ObtenirParEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(Clients.FirstOrDefault(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)));

    Task<List<Client>> IClientRepository.ListerTousAsync(CancellationToken ct) =>
        Task.FromResult(Clients.ToList());

    Task IClientRepository.AjouterAsync(Client client, CancellationToken ct)
    {
        Clients.Add(client);
        return Task.CompletedTask;
    }

    Task IClientRepository.MettreAJourAsync(Client client, CancellationToken ct) => Task.CompletedTask;

    // IEmployeRepository
    Task<Employe?> IEmployeRepository.ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Employes.FirstOrDefault(e => e.Id == id));

    Task<Employe?> IEmployeRepository.ObtenirParEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(Employes.FirstOrDefault(e => string.Equals(e.Email, email, StringComparison.OrdinalIgnoreCase)));

    Task<List<Employe>> IEmployeRepository.ListerTousAsync(CancellationToken ct) =>
        Task.FromResult(Employes.ToList());

    Task IEmployeRepository.AjouterAsync(Employe employe, CancellationToken ct)
    {
        Employes.Add(employe);
        return Task.CompletedTask;
    }

    Task IEmployeRepository.MettreAJourAsync(Employe employe, CancellationToken ct) => Task.CompletedTask;

    // ITypeChambreRepository
    Task<TypeChambre?> ITypeChambreRepository.ObtenirAvecReglesAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(TypesChambre.FirstOrDefault(t => t.Id == id));

    Task<List<TypeChambre>> ITypeChambreRepository.ListerAvecReglesEtImagesAsync(CancellationToken ct) =>
        Task.FromResult(TypesChambre.ToList());

    Task ITypeChambreRepository.AjouterAsync(TypeChambre type, CancellationToken ct)
    {
        TypesChambre.Add(type);
        return Task.CompletedTask;
    }

    Task ITypeChambreRepository.MettreAJourAsync(TypeChambre type, CancellationToken ct) => Task.CompletedTask;

    Task ITypeChambreRepository.SupprimerAsync(Guid id, CancellationToken ct)
    {
        TypesChambre.RemoveAll(t => t.Id == id);
        return Task.CompletedTask;
    }

    Task<RegleTarifaire?> ITypeChambreRepository.ObtenirRegleParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(TypesChambre.SelectMany(t => t.ReglesTarifaires).FirstOrDefault(r => r.Id == id));

    Task ITypeChambreRepository.AjouterRegleAsync(RegleTarifaire regle, CancellationToken ct)
    {
        TypesChambre.First(t => t.Id == regle.TypeChambreId).ReglesTarifaires.Add(regle);
        return Task.CompletedTask;
    }

    Task ITypeChambreRepository.MettreAJourRegleAsync(RegleTarifaire regle, CancellationToken ct) => Task.CompletedTask;

    Task ITypeChambreRepository.SupprimerRegleAsync(Guid id, CancellationToken ct)
    {
        foreach (var t in TypesChambre)
        {
            var r = t.ReglesTarifaires.FirstOrDefault(x => x.Id == id);
            if (r is not null) t.ReglesTarifaires.Remove(r);
        }
        return Task.CompletedTask;
    }

    Task ITypeChambreRepository.AjouterImageAsync(ImageChambre image, CancellationToken ct)
    {
        TypesChambre.First(t => t.Id == image.TypeChambreId).Images.Add(image);
        return Task.CompletedTask;
    }

    Task ITypeChambreRepository.SupprimerImageAsync(Guid id, CancellationToken ct)
    {
        foreach (var t in TypesChambre)
        {
            var img = t.Images.FirstOrDefault(x => x.Id == id);
            if (img is not null) t.Images.Remove(img);
        }
        return Task.CompletedTask;
    }

    // IChambreRepository
    Task<Chambre?> IChambreRepository.ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Chambres.FirstOrDefault(c => c.Id == id));

    Task<Chambre?> IChambreRepository.ObtenirParNumeroAsync(string numero, CancellationToken ct) =>
        Task.FromResult(Chambres.FirstOrDefault(c => string.Equals(c.Numero, numero, StringComparison.OrdinalIgnoreCase)));

    Task<List<Chambre>> IChambreRepository.ListerToutesAsync(CancellationToken ct) =>
        Task.FromResult(Chambres.OrderBy(c => c.Numero).ToList());

    Task<Chambre?> IChambreRepository.TrouverPremiereDisponibleAsync(
        Guid typeChambreId, DateTime arrivee, DateTime depart, CancellationToken ct)
    {
        var chambre = Chambres
            .Where(c => c.TypeChambreId == typeChambreId
                     && c.Statut != StatutChambre.HorsService
                     && !NuitsChambre.Any(n => n.ChambreId == c.Id
                                            && n.Date >= arrivee.Date
                                            && n.Date < depart.Date
                                            && n.Etat != EtatNuit.Libre))
            .OrderBy(c => c.Numero)
            .FirstOrDefault();

        return Task.FromResult(chambre);
    }

    Task<int> IChambreRepository.CompterDisponiblesParTypeAsync(
        Guid typeChambreId, DateTime arrivee, DateTime depart, CancellationToken ct)
    {
        var count = Chambres.Count(c =>
            c.TypeChambreId == typeChambreId
            && c.Statut != StatutChambre.HorsService
            && !NuitsChambre.Any(n => n.ChambreId == c.Id
                                   && n.Date >= arrivee.Date
                                   && n.Date < depart.Date
                                   && n.Etat != EtatNuit.Libre));
        return Task.FromResult(count);
    }

    Task IChambreRepository.AjouterAsync(Chambre chambre, CancellationToken ct)
    {
        Chambres.Add(chambre);
        return Task.CompletedTask;
    }

    Task IChambreRepository.MettreAJourAsync(Chambre chambre, CancellationToken ct) => Task.CompletedTask;
    Task IChambreRepository.MettreAJourStatutAsync(Chambre chambre, CancellationToken ct) => Task.CompletedTask;

    Task IChambreRepository.SupprimerAsync(Guid id, CancellationToken ct)
    {
        Chambres.RemoveAll(c => c.Id == id);
        return Task.CompletedTask;
    }

    // INuitChambreRepository
    Task<NuitChambre?> INuitChambreRepository.ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(NuitsChambre.FirstOrDefault(n => n.Id == id));

    Task<List<NuitChambre>> INuitChambreRepository.ObtenirParChambreEtPeriodeAsync(
        Guid chambreId, DateTime arrivee, DateTime depart, CancellationToken ct)
    {
        var list = NuitsChambre
            .Where(n => n.ChambreId == chambreId && n.Date >= arrivee.Date && n.Date < depart.Date)
            .ToList();
        return Task.FromResult(list);
    }

    Task<List<NuitChambre>> INuitChambreRepository.ListerParPeriodeAsync(
        DateTime debut, DateTime fin, CancellationToken ct) =>
        Task.FromResult(NuitsChambre.Where(n => n.Date >= debut.Date && n.Date < fin.Date).ToList());

    Task INuitChambreRepository.AjouterAsync(NuitChambre nuit, CancellationToken ct)
    {
        if (NuitsChambre.Any(n => n.ChambreId == nuit.ChambreId && n.Date == nuit.Date))
            throw new AucuneDisponibiliteException();

        NuitsChambre.Add(nuit);
        return Task.CompletedTask;
    }

    Task<bool> INuitChambreRepository.ReserverExistanteAsync(NuitChambre nuit, CancellationToken ct) =>
        Task.FromResult(true);

    Task INuitChambreRepository.MettreAJourEtatAsync(NuitChambre nuit, CancellationToken ct) => Task.CompletedTask;
    Task INuitChambreRepository.LibererAsync(NuitChambre nuit, CancellationToken ct) => Task.CompletedTask;

    // IReservationRepository
    Task<Reservation?> IReservationRepository.ObtenirAvecDetailsAsync(Guid id, CancellationToken ct)
    {
        var reservation = Reservations.FirstOrDefault(r => r.Id == id);
        if (reservation is null)
            return Task.FromResult<Reservation?>(null);

        HydraterDetails(reservation);
        return Task.FromResult<Reservation?>(reservation);
    }

    Task<Reservation?> IReservationRepository.ObtenirAvecPaiementsAsync(Guid id, CancellationToken ct)
    {
        var reservation = Reservations.FirstOrDefault(r => r.Id == id);
        if (reservation is null)
            return Task.FromResult<Reservation?>(null);

        reservation.Paiements.Clear();
        foreach (var p in Paiements.Where(p => p.ReservationId == id))
        {
            reservation.Paiements.Add(p);
        }

        return Task.FromResult<Reservation?>(reservation);
    }

    Task<Reservation?> IReservationRepository.ObtenirAvecPaiementsPourMiseAJourAsync(Guid id, CancellationToken ct) =>
        ((IReservationRepository)this).ObtenirAvecPaiementsAsync(id, ct);

    Task<Reservation?> IReservationRepository.ObtenirParReferenceAsync(string reference, CancellationToken ct)
    {
        var reservation = Reservations.FirstOrDefault(r => r.Reference == reference);
        if (reservation is not null) HydraterDetails(reservation);
        return Task.FromResult(reservation);
    }

    Task<List<Reservation>> IReservationRepository.ListerParClientAsync(Guid clientId, CancellationToken ct) =>
        Task.FromResult(Reservations.Where(r => r.ClientId == clientId).OrderByDescending(r => r.DateArrivee).ToList());

    Task<List<Reservation>> IReservationRepository.RechercherAsync(
        StatutReservation? statut, DateTime? du, DateTime? au, CancellationToken ct)
    {
        var q = Reservations.AsEnumerable();
        if (statut.HasValue) q = q.Where(r => r.Statut == statut.Value);
        if (du.HasValue) q = q.Where(r => r.DateDepart >= du.Value.Date);
        if (au.HasValue) q = q.Where(r => r.DateArrivee <= au.Value.Date);
        return Task.FromResult(q.OrderByDescending(r => r.DateArrivee).ToList());
    }

    Task IReservationRepository.AjouterAsync(Reservation reservation, CancellationToken ct)
    {
        Reservations.Add(reservation);
        return Task.CompletedTask;
    }

    Task IReservationRepository.MettreAJourStatutAsync(Reservation reservation, CancellationToken ct) => Task.CompletedTask;
    Task IReservationRepository.MettreAJourEmployeEtJetonAsync(Reservation reservation, CancellationToken ct) => Task.CompletedTask;

    // IPaiementRepository
    Task<Paiement?> IPaiementRepository.ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Paiements.FirstOrDefault(p => p.Id == id));

    Task<List<Paiement>> IPaiementRepository.ListerParReservationAsync(Guid reservationId, CancellationToken ct) =>
        Task.FromResult(Paiements.Where(p => p.ReservationId == reservationId).ToList());

    Task<decimal> IPaiementRepository.SommeValideeAsync(DateTime? du, DateTime? au, CancellationToken ct)
    {
        var q = Paiements.Where(p => p.Statut == StatutPaiement.Valide);
        if (du.HasValue) q = q.Where(p => p.DatePaiement >= du.Value);
        if (au.HasValue) q = q.Where(p => p.DatePaiement <= au.Value);
        return Task.FromResult(q.Sum(p => p.Montant));
    }

    Task IPaiementRepository.AjouterAsync(Paiement paiement, CancellationToken ct)
    {
        Paiements.Add(paiement);
        return Task.CompletedTask;
    }

    Task IPaiementRepository.MettreAJourStatutAsync(Paiement paiement, CancellationToken ct) => Task.CompletedTask;

    // IEmailOutboxRepository
    Task IEmailOutboxRepository.AjouterAsync(EmailOutbox email, CancellationToken ct)
    {
        Emails.Add(email);
        return Task.CompletedTask;
    }

    Task<List<EmailOutbox>> IEmailOutboxRepository.ListerAEnvoyerAsync(int limite, CancellationToken ct) =>
        Task.FromResult(Emails
            .Where(e => e.Statut == StatutEnvoi.EnAttente || (e.Statut == StatutEnvoi.Echec && e.Tentatives < 3))
            .Take(limite)
            .ToList());

    Task IEmailOutboxRepository.MettreAJourAsync(EmailOutbox email, CancellationToken ct) => Task.CompletedTask;

    // IAlerteRepository
    Task<Alerte?> IAlerteRepository.ObtenirParIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Alertes.FirstOrDefault(a => a.Id == id));

    Task<bool> IAlerteRepository.ExisteNonLueAsync(TypeAlerte type, Guid reservationId, CancellationToken ct) =>
        Task.FromResult(Alertes.Any(a => a.Type == type && a.ReservationId == reservationId && !a.EstLue));

    Task<List<Alerte>> IAlerteRepository.ListerNonLuesAsync(CancellationToken ct) =>
        Task.FromResult(Alertes.Where(a => !a.EstLue).OrderByDescending(a => a.DateCreation).ToList());

    Task<List<Alerte>> IAlerteRepository.ListerToutesAsync(int limite, CancellationToken ct) =>
        Task.FromResult(Alertes.OrderByDescending(a => a.DateCreation).Take(limite).ToList());

    Task IAlerteRepository.AjouterAsync(Alerte alerte, CancellationToken ct)
    {
        Alertes.Add(alerte);
        return Task.CompletedTask;
    }

    Task IAlerteRepository.MarquerCommeLueAsync(Guid id, CancellationToken ct) => Task.CompletedTask;

    // IEmailSender
    Task IEmailSender.EnvoyerAsync(string destinataire, string sujet, string corps, CancellationToken ct)
    {
        if (SimulerEchecEmail)
            throw new InvalidOperationException("Échec SMTP simulé.");

        SentEmails.Add((destinataire, sujet, corps));
        return Task.CompletedTask;
    }

    private void HydraterDetails(Reservation reservation)
    {
        reservation.NuitsChambres.Clear();
        foreach (var n in NuitsChambre.Where(n => n.ReservationId == reservation.Id))
        {
            var ch = Chambres.First(c => c.Id == n.ChambreId);
            typeof(NuitChambre).GetProperty(nameof(NuitChambre.Chambre))!.SetValue(n, ch);
            reservation.NuitsChambres.Add(n);
        }

        reservation.Paiements.Clear();
        foreach (var p in Paiements.Where(p => p.ReservationId == reservation.Id))
        {
            reservation.Paiements.Add(p);
        }
    }
}
