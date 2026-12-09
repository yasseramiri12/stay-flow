using System.Security.Claims;
using HotelReservation.Application.Reservations;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api")]
[Authorize(Roles = "Receptionniste,Admin")]
public sealed class SejourApiController : ControllerBase
{
    private readonly SejourService _sejour;

    public SejourApiController(SejourService sejour)
    {
        _sejour = sejour;
    }

    [HttpPost("reservations/{id:guid}/check-in")]
    public async Task<IActionResult> CheckIn(Guid id, CancellationToken ct)
    {
        var employeId = GetEmployeId();
        await _sejour.CheckInAsync(id, employeId, ct);
        return NoContent();
    }

    [HttpPost("sejour/check-in-qr")]
    public async Task<IActionResult> CheckInParQr([FromBody] CheckInQrRequest request, CancellationToken ct)
    {
        var employeId = GetEmployeId();
        var reservationId = await _sejour.CheckInParQrAsync(request.JetonQr, employeId, ct);
        return Ok(new { reservationId });
    }

    [HttpPost("reservations/{id:guid}/check-out")]
    public async Task<IActionResult> CheckOut(Guid id, CancellationToken ct)
    {
        await _sejour.CheckOutAsync(id, ct);
        return NoContent();
    }

    private Guid? GetEmployeId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}
