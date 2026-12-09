using System.Security.Claims;
using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Queries;
using HotelReservation.Application.Reservations;
using HotelReservation.Domain.Enum;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api/reservations")]
[Authorize]
public sealed class ReservationsApiController : ControllerBase
{
    private readonly ReservationService _reservationService;
    private readonly SejourService _sejourService;
    private readonly BonReservationService _bonService;
    private readonly HotelQueryService _queries;
    private readonly IReservationRepository _reservations;

    public ReservationsApiController(
        ReservationService reservationService,
        SejourService sejourService,
        BonReservationService bonService,
        HotelQueryService queries,
        IReservationRepository reservations)
    {
        _reservationService = reservationService;
        _sejourService = sejourService;
        _bonService = bonService;
        _queries = queries;
        _reservations = reservations;
    }

    [HttpPost]
    [Authorize(Roles = "Client,Receptionniste,Admin")]
    public async Task<ActionResult<ReservationResultat>> Reserver(
        [FromBody] ReserverRequest request,
        CancellationToken ct)
    {
        var effectiveRequest = request;
        if (User.IsInRole("Client"))
        {
            var callerId = GetCallerId();
            if (request.ClientId != Guid.Empty && request.ClientId != callerId)
                return Forbid();

            effectiveRequest = request with { ClientId = callerId };
        }

        var resultat = await _reservationService.ReserverAsync(effectiveRequest, ct);
        return CreatedAtAction(nameof(Obtenir), new { id = resultat.ReservationId }, resultat);
    }

    [HttpGet]
    [Authorize(Roles = "Receptionniste,Admin")]
    public async Task<ActionResult<List<ReservationResumeDto>>> Rechercher(
        [FromQuery] StatutReservation? statut,
        [FromQuery] DateTime? du,
        [FromQuery] DateTime? au,
        CancellationToken ct)
    {
        var liste = await _queries.RechercherReservationsAsync(statut, du, au, ct);
        return Ok(liste);
    }

    [HttpGet("mes")]
    [Authorize(Roles = "Client")]
    public async Task<ActionResult<List<ReservationResumeDto>>> MesReservations(CancellationToken ct)
    {
        var callerId = GetCallerId();
        var liste = await _queries.ObtenirReservationsClientAsync(callerId, ct);
        return Ok(liste);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Client,Receptionniste,Admin")]
    public async Task<ActionResult<ReservationDetailDto>> Obtenir(Guid id, CancellationToken ct)
    {
        var reservation = await _reservations.ObtenirAvecDetailsAsync(id, ct);
        if (reservation is null)
            return NotFound();

        if (User.IsInRole("Client") && reservation.ClientId != GetCallerId())
            return Forbid();

        var dto = new ReservationDetailDto(
            reservation.Id,
            reservation.Reference,
            reservation.DateArrivee,
            reservation.DateDepart,
            reservation.NbPersonnes,
            reservation.Statut,
            reservation.MontantTotal,
            reservation.CalculerSolde(),
            reservation.ClientId,
            reservation.EmployeId,
            reservation.NuitsChambres.Select(n => new NuitReservationDto(
                n.Id, n.Date, n.Etat, n.PrixApplique, n.ChambreId, n.Chambre?.Numero)).ToList(),
            reservation.Paiements.Select(p => new PaiementDto(
                p.Id, p.Montant, p.ModePaiement, p.Statut, p.DatePaiement)).ToList());

        return Ok(dto);
    }

    [HttpPost("{id:guid}/confirmer")]
    [Authorize(Roles = "Receptionniste,Admin")]
    public async Task<IActionResult> Confirmer(Guid id, CancellationToken ct)
    {
        await _sejourService.ConfirmerAsync(id, ct);
        return Ok(new { message = "Réservation confirmée." });
    }

    [HttpPost("{id:guid}/annuler")]
    [Authorize(Roles = "Client,Receptionniste,Admin")]
    public async Task<IActionResult> Annuler(Guid id, CancellationToken ct)
    {
        if (User.IsInRole("Client"))
        {
            var reservation = await _reservations.ObtenirAvecDetailsAsync(id, ct);
            if (reservation is null)
                return NotFound();
            if (reservation.ClientId != GetCallerId())
                return Forbid();
        }

        await _sejourService.AnnulerAsync(id, ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/bon")]
    [Authorize(Roles = "Client,Receptionniste,Admin")]
    public async Task<IActionResult> TelechargerBon(Guid id, CancellationToken ct)
    {
        if (User.IsInRole("Client"))
        {
            var reservation = await _reservations.ObtenirAvecDetailsAsync(id, ct);
            if (reservation is null)
                return NotFound();
            if (reservation.ClientId != GetCallerId())
                return Forbid();
        }

        var bon = await _bonService.GenererBonAsync(id, ct);
        return File(bon.PdfBytes, "application/pdf", $"{bon.Reference}.pdf");
    }

    private Guid GetCallerId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(raw, out var id) ? id : throw new UnauthorizedAccessException("Identifiant utilisateur invalide.");
    }
}
