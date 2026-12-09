using HotelReservation.Application.Paiements;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api")]
[Authorize]
public sealed class PaiementsApiController : ControllerBase
{
    private readonly PaiementService _paiements;

    public PaiementsApiController(PaiementService paiements)
    {
        _paiements = paiements;
    }

    [HttpPost("reservations/{id:guid}/paiements")]
    [Authorize(Roles = "Receptionniste,Admin")]
    public async Task<ActionResult<PaiementResultatDto>> Enregistrer(
        Guid id,
        [FromBody] EnregistrerPaiementRequest request,
        CancellationToken ct)
    {
        var solde = await _paiements.EnregistrerAsync(id, request.Montant, request.Mode, ct);
        return Ok(new PaiementResultatDto(solde));
    }

    [HttpPost("paiements/{id:guid}/rembourser")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Rembourser(Guid id, CancellationToken ct)
    {
        await _paiements.RembourserAsync(id, ct);
        return NoContent();
    }
}
