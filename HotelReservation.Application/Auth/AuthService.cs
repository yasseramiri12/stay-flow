using HotelReservation.Application.Abstractions;
using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Auth;

public record InscriptionClientRequest(
    string Nom,
    string Prenom,
    string Email,
    string MotDePasse,
    string Telephone,
    string Pays);

public record ConnexionRequest(string Email, string MotDePasse);

public record AuthResultat(
    Guid UtilisateurId,
    string Email,
    string Role,
    string NomComplet);

public class AuthService
{
    private readonly IClientRepository _clients;
    private readonly IEmployeRepository _employes;
    private readonly IPasswordHasher _hasher;

    public AuthService(
        IClientRepository clients,
        IEmployeRepository employes,
        IPasswordHasher hasher)
    {
        _clients = clients;
        _employes = employes;
        _hasher = hasher;
    }

    public async Task<AuthResultat> InscrireClientAsync(
        InscriptionClientRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Nom))
            throw new ArgumentException("Le nom est obligatoire.");
        if (string.IsNullOrWhiteSpace(request.Prenom))
            throw new ArgumentException("Le prénom est obligatoire.");
        if (string.IsNullOrWhiteSpace(request.Email))
            throw new ArgumentException("L'adresse e-mail est obligatoire.");
        if (string.IsNullOrWhiteSpace(request.MotDePasse) || request.MotDePasse.Length < 6)
            throw new ArgumentException("Le mot de passe doit contenir au moins 6 caractères.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await _clients.ObtenirParEmailAsync(email, ct) is not null
            || await _employes.ObtenirParEmailAsync(email, ct) is not null)
        {
            throw new InvalidOperationException($"Un compte existe déjà pour l'e-mail {email}.");
        }

        var hash = _hasher.Hash(request.MotDePasse);
        var client = new Client(
            request.Nom.Trim(),
            request.Prenom.Trim(),
            email,
            hash,
            request.Telephone.Trim(),
            request.Pays.Trim());

        await _clients.AjouterAsync(client, ct);

        return new AuthResultat(client.Id, client.Email, "Client", $"{client.Prenom} {client.Nom}");
    }

    public async Task<AuthResultat> AuthentifierClientAsync(
        ConnexionRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.MotDePasse))
            throw new UnauthorizedAccessException("Identifiants invalides.");

        var email = request.Email.Trim().ToLowerInvariant();
        var client = await _clients.ObtenirParEmailAsync(email, ct);

        if (client is null || !client.EstActif || !_hasher.Verify(request.MotDePasse, client.MotDePasseHash))
            throw new UnauthorizedAccessException("Identifiants invalides.");

        return new AuthResultat(client.Id, client.Email, "Client", $"{client.Prenom} {client.Nom}");
    }

    public async Task<AuthResultat> AuthentifierEmployeAsync(
        ConnexionRequest request,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.MotDePasse))
            throw new UnauthorizedAccessException("Identifiants invalides.");

        var email = request.Email.Trim().ToLowerInvariant();
        var employe = await _employes.ObtenirParEmailAsync(email, ct);

        if (employe is null || !employe.EstActif || !_hasher.Verify(request.MotDePasse, employe.MotDePasseHash))
            throw new UnauthorizedAccessException("Identifiants invalides.");

        return new AuthResultat(employe.Id, employe.Email, employe.Role.ToString(), employe.Poste);
    }
}
