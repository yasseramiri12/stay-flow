using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Gestion;
using HotelReservation.Application.Queries;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api")]
public sealed class ChambresApiController : ControllerBase
{
    private readonly GestionTypesChambreService _types;
    private readonly HotelQueryService _queries;
    private readonly IChambreRepository _chambres;
    private readonly INuitChambreRepository _nuits;

    public ChambresApiController(
        GestionTypesChambreService types,
        HotelQueryService queries,
        IChambreRepository chambres,
        INuitChambreRepository nuits)
    {
        _types = types;
        _queries = queries;
        _chambres = chambres;
        _nuits = nuits;
    }

    [HttpGet("types-chambre")]
    [AllowAnonymous]
    public async Task<ActionResult<List<TypeChambreDto>>> ListerTypesChambre(CancellationToken ct)
    {
        var types = await _types.ListerAsync(ct);
        var dtos = types.Select(t => new TypeChambreDto(
            t.Id,
            t.Nom,
            t.Description,
            t.Capacite,
            t.PrixBase,
            t.Equipements,
            t.Images.OrderBy(i => i.Ordre).Select(i => i.Url).ToList())).ToList();

        return Ok(dtos);
    }

    [HttpGet("disponibilites")]
    [AllowAnonymous]
    public async Task<ActionResult<List<DisponibiliteTypeDto>>> RechercherDisponibilites(
        [FromQuery] DateTime arrivee,
        [FromQuery] DateTime depart,
        [FromQuery] int personnes = 1,
        [FromQuery] int pointsFidelite = 0,
        CancellationToken ct = default)
    {
        var resultat = await _queries.RechercherDisponibilitesAsync(arrivee, depart, personnes, pointsFidelite, ct);
        return Ok(resultat);
    }

    [HttpGet("planning")]
    [Authorize(Roles = "Receptionniste,Admin")]
    public async Task<ActionResult<List<PlanningChambreDto>>> ObtenirPlanning(
        [FromQuery] DateTime? debut,
        [FromQuery] DateTime? fin,
        CancellationToken ct = default)
    {
        var d = (debut ?? DateTime.UtcNow).Date;
        var f = (fin ?? d.AddDays(7)).Date;
        if (f <= d)
            throw new ArgumentException("La date de fin doit être après la date de début.");

        var chambres = await _chambres.ListerToutesAsync(ct);
        var nuits = await _nuits.ListerParPeriodeAsync(d, f, ct);

        var result = chambres.Select(c => new PlanningChambreDto(
            c.Id,
            c.Numero,
            c.Etage,
            c.Statut,
            c.TypeChambreId,
            nuits.Where(n => n.ChambreId == c.Id)
                 .Select(n => new PlanningNuitDto(n.Id, n.Date, n.Etat, n.PrixApplique, n.ChambreId, n.ReservationId))
                 .ToList())).ToList();

        return Ok(result);
    }
}
