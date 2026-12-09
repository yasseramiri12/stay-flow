using HotelReservation.Application.Alertes;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api/alertes")]
[Authorize(Roles = "Receptionniste,Admin")]
public sealed class AlertesApiController : ControllerBase
{
    private readonly AlerteService _alertes;

    public AlertesApiController(AlerteService alertes)
    {
        _alertes = alertes;
    }

    [HttpGet]
    public async Task<ActionResult<List<AlerteDto>>> Lister(
        [FromQuery] bool nonLuesSeulement = true,
        CancellationToken ct = default)
    {
        var list = nonLuesSeulement
            ? await _alertes.ListerNonLuesAsync(ct)
            : await _alertes.ListerToutesAsync(ct: ct);

        return Ok(list.Select(a => new AlerteDto(
            a.Id, a.Type, a.Message, a.Severite, a.EstLue, a.DateCreation, a.ReservationId)).ToList());
    }

    [HttpPost("{id:guid}/lue")]
    public async Task<IActionResult> MarquerCommeLue(Guid id, CancellationToken ct)
    {
        await _alertes.MarquerCommeLueAsync(id, ct);
        return NoContent();
    }
}
