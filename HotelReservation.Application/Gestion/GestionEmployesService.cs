using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enum;

namespace HotelReservation.Application.Gestion;

public class GestionEmployesService
{
    private readonly IEmployeRepository _employes;
    private readonly IClientRepository _clients;
    private readonly IPasswordHasher _hasher;

    public GestionEmployesService(
        IEmployeRepository employes,
        IClientRepository clients,
        IPasswordHasher hasher)
    {
        _employes = employes;
        _clients = clients;
        _hasher = hasher;
    }

    public Task<List<Employe>> ListerAsync(CancellationToken ct = default) =>
        _employes.ListerTousAsync(ct);

    public async Task<Employe> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        await _employes.ObtenirParIdAsync(id, ct)
        ?? throw new KeyNotFoundException($"Employé introuvable : {id}.");

    public async Task<Employe> CreerAsync(
        string poste,
        RoleEmploye role,
        DateTime dateEmbauche,
        string email,
        string motDePasse,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(poste))
            throw new ArgumentException("Le poste est obligatoire.");
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("L'adresse e-mail est obligatoire.");
        if (string.IsNullOrWhiteSpace(motDePasse) || motDePasse.Length < 6)
            throw new ArgumentException("Le mot de passe doit contenir au moins 6 caractères.");

        var normalizedEmail = email.Trim().ToLowerInvariant();
        if (await _employes.ObtenirParEmailAsync(normalizedEmail, ct) is not null
            || await _clients.ObtenirParEmailAsync(normalizedEmail, ct) is not null)
        {
            throw new InvalidOperationException($"Un utilisateur existe déjà pour l'e-mail {normalizedEmail}.");
        }

        var hash = _hasher.Hash(motDePasse);
        var employe = new Employe(poste.Trim(), role, dateEmbauche.Date, normalizedEmail, hash);
        await _employes.AjouterAsync(employe, ct);
        return employe;
    }

    public async Task ModifierAsync(Guid id, string poste, RoleEmploye role, CancellationToken ct = default)
    {
        var employe = await ObtenirAsync(id, ct);
        employe.Modifier(poste.Trim(), role);
        await _employes.MettreAJourAsync(employe, ct);
    }

    public async Task ActiverAsync(Guid id, CancellationToken ct = default)
    {
        var employe = await ObtenirAsync(id, ct);
        employe.Activer();
        await _employes.MettreAJourAsync(employe, ct);
    }

    public async Task DesactiverAsync(Guid id, CancellationToken ct = default)
    {
        var employe = await ObtenirAsync(id, ct);
        employe.Desactiver();
        await _employes.MettreAJourAsync(employe, ct);
    }

    public async Task ChangerActivationAsync(Guid id, bool actif, CancellationToken ct = default)
    {
        if (actif) await ActiverAsync(id, ct);
        else await DesactiverAsync(id, ct);
    }
}
