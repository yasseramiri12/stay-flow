using System.Security.Claims;
using HotelReservation.Application.Gestion;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api/client")]
[Authorize(Roles = "Client")]
public sealed class ClientApiController : ControllerBase
{
    private readonly GestionClientsService _clients;

    public ClientApiController(GestionClientsService clients)
    {
        _clients = clients;
    }

    [HttpGet("profil")]
    public async Task<ActionResult<ClientDto>> ObtenirProfil(CancellationToken ct)
    {
        var id = GetCallerId();
        var c = await _clients.ObtenirAsync(id, ct);
        return Ok(new ClientDto(c.Id, c.Email, c.EstActif, c.Nom, c.Prenom, c.Telephone, c.Pays, c.PointsFidelite));
    }

    [HttpPut("profil")]
    public async Task<IActionResult> ModifierProfil([FromBody] ModifierClientRequest req, CancellationToken ct)
    {
        var id = GetCallerId();
        await _clients.ModifierProfilAsync(id, req.Nom, req.Prenom, req.Telephone, req.Pays, ct);
        return NoContent();
    }

    private Guid GetCallerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : throw new UnauthorizedAccessException("Identifiant utilisateur invalide.");
    }
}
