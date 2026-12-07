using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Exceptions;
using HotelReservation.Domain.Entities;

namespace HotelReservation.Application.Gestion;

public class GestionClientsService
{
    private readonly IClientRepository _clients;

    public GestionClientsService(IClientRepository clients)
    {
        _clients = clients;
    }

    public Task<List<Client>> ListerAsync(CancellationToken ct = default) =>
        _clients.ListerTousAsync(ct);

    public async Task<Client> ObtenirAsync(Guid id, CancellationToken ct = default) =>
        await _clients.ObtenirParIdAsync(id, ct)
        ?? throw new ClientIntrouvableException(id);

    public async Task ModifierProfilAsync(
        Guid id,
        string nom,
        string prenom,
        string telephone,
        string pays,
        CancellationToken ct = default)
    {
        var client = await ObtenirAsync(id, ct);
        client.ModifierProfil(nom.Trim(), prenom.Trim(), telephone.Trim(), pays.Trim());
        await _clients.MettreAJourAsync(client, ct);
    }

    public async Task AjouterPointsFideliteAsync(Guid id, int points, CancellationToken ct = default)
    {
        var client = await ObtenirAsync(id, ct);
        client.AjouterPointsFidelite(points);
        await _clients.MettreAJourAsync(client, ct);
    }

    public async Task ActiverAsync(Guid id, CancellationToken ct = default)
    {
        var client = await ObtenirAsync(id, ct);
        client.Activer();
        await _clients.MettreAJourAsync(client, ct);
    }

    public async Task DesactiverAsync(Guid id, CancellationToken ct = default)
    {
        var client = await ObtenirAsync(id, ct);
        client.Desactiver();
        await _clients.MettreAJourAsync(client, ct);
    }

    public async Task ChangerActivationAsync(Guid id, bool actif, CancellationToken ct = default)
    {
        if (actif) await ActiverAsync(id, ct);
        else await DesactiverAsync(id, ct);
    }
}
