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

    public ChambresApiController(GestionTypesChambreService types, HotelQueryService queries)
    {
        _types = types;
        _queries = queries;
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
}
