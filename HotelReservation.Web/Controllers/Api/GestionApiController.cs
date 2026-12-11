using HotelReservation.Application.Abstractions;
using HotelReservation.Application.Gestion;
using HotelReservation.Application.Queries;
using HotelReservation.Web.Models.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api/gestion")]
[Authorize(Roles = "Receptionniste,Admin")]
public sealed class GestionApiController : ControllerBase
{
    private readonly GestionTypesChambreService _types;
    private readonly GestionChambresService _chambres;
    private readonly GestionClientsService _clients;
    private readonly GestionEmployesService _employes;
    private readonly HotelQueryService _queries;
    private readonly IReservationRepository _reservations;
    private readonly IPaiementRepository _paiements;

    public GestionApiController(
        GestionTypesChambreService types,
        GestionChambresService chambres,
        GestionClientsService clients,
        GestionEmployesService employes,
        HotelQueryService queries,
        IReservationRepository reservations,
        IPaiementRepository paiements)
    {
        _types = types;
        _chambres = chambres;
        _clients = clients;
        _employes = employes;
        _queries = queries;
        _reservations = reservations;
        _paiements = paiements;
    }

    // --- Types de chambre & Règles tarifaires ---

    [HttpGet("types-chambre")]
    public async Task<ActionResult<List<TypeChambreDto>>> ListerTypes(CancellationToken ct)
    {
        var list = await _types.ListerAsync(ct);
        return Ok(list.Select(t => new TypeChambreDto(
            t.Id, t.Nom, t.Description, t.Capacite, t.PrixBase, t.Equipements,
            t.Images.OrderBy(i => i.Ordre).Select(i => i.Url).ToList())).ToList());
    }

    [HttpPost("types-chambre")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<TypeChambreDto>> CreerType(
        [FromBody] CreerTypeChambreRequest req, CancellationToken ct)
    {
        var t = await _types.CreerAsync(req.Nom, req.Description, req.Capacite, req.PrixBase, req.Equipements, ct);
        return StatusCode(StatusCodes.Status201Created, new TypeChambreDto(
            t.Id, t.Nom, t.Description, t.Capacite, t.PrixBase, t.Equipements, Array.Empty<string>()));
    }

    [HttpPut("types-chambre/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ModifierType(
        Guid id, [FromBody] ModifierTypeChambreRequest req, CancellationToken ct)
    {
        await _types.ModifierAsync(id, req.Nom, req.Description, req.Capacite, req.PrixBase, req.Equipements, ct);
        return NoContent();
    }

    [HttpDelete("types-chambre/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SupprimerType(Guid id, CancellationToken ct)
    {
        await _types.SupprimerAsync(id, ct);
        return NoContent();
    }

    [HttpGet("regles")]
    public async Task<ActionResult<List<RegleTarifaireDto>>> ListerRegles(CancellationToken ct)
    {
        var types = await _types.ListerAsync(ct);
        var regles = types.SelectMany(t => t.ReglesTarifaires)
            .Select(r => new RegleTarifaireDto(r.Id, r.Nom, r.Type, r.Coefficient, r.DateDebut, r.DateFin, r.TypeChambreId))
            .ToList();
        return Ok(regles);
    }

    [HttpPost("types-chambre/{typeId:guid}/regles")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RegleTarifaireDto>> AjouterRegle(
        Guid typeId, [FromBody] CreerRegleTarifaireRequest req, CancellationToken ct)
    {
        var r = await _types.AjouterRegleAsync(typeId, req.Nom, req.Type, req.Coefficient, req.DateDebut, req.DateFin, ct);
        return StatusCode(StatusCodes.Status201Created, new RegleTarifaireDto(
            r.Id, r.Nom, r.Type, r.Coefficient, r.DateDebut, r.DateFin, r.TypeChambreId));
    }

    [HttpPut("regles/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ModifierRegle(
        Guid id, [FromBody] ModifierRegleTarifaireRequest req, CancellationToken ct)
    {
        await _types.ModifierRegleAsync(id, req.Nom, req.Type, req.Coefficient, req.DateDebut, req.DateFin, ct);
        return NoContent();
    }

    [HttpDelete("regles/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SupprimerRegle(Guid id, CancellationToken ct)
    {
        await _types.SupprimerRegleAsync(id, ct);
        return NoContent();
    }

    // --- Chambres & Disponibilités ---

    [HttpGet("chambres")]
    public async Task<ActionResult<List<ChambreDto>>> ListerChambres(CancellationToken ct)
    {
        var list = await _chambres.ListerAsync(ct);
        return Ok(list.Select(c => new ChambreDto(c.Id, c.Numero, c.Etage, c.Statut, c.TypeChambreId)).ToList());
    }

    [HttpPost("chambres")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ChambreDto>> CreerChambre(
        [FromBody] CreerChambreRequest req, CancellationToken ct)
    {
        var c = await _chambres.CreerAsync(req.Numero, req.Etage, req.TypeChambreId, ct);
        return StatusCode(StatusCodes.Status201Created, new ChambreDto(c.Id, c.Numero, c.Etage, c.Statut, c.TypeChambreId));
    }

    [HttpPut("chambres/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ModifierChambre(
        Guid id, [FromBody] ModifierChambreRequest req, CancellationToken ct)
    {
        await _chambres.ModifierAsync(id, req.Numero, req.Etage, req.TypeChambreId, ct);
        return NoContent();
    }

    [HttpPost("chambres/{id:guid}/disponible")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MarquerDisponible(Guid id, CancellationToken ct)
    {
        await _chambres.MarquerDisponibleAsync(id, ct);
        return NoContent();
    }

    [HttpPost("chambres/{id:guid}/hors-service")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MettreHorsService(Guid id, CancellationToken ct)
    {
        await _chambres.MettreHorsServiceAsync(id, ct);
        return NoContent();
    }

    [HttpPost("chambres/{id:guid}/bloquer-nuit")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BloquerNuit(Guid id, [FromBody] NuitActionRequest req, CancellationToken ct)
    {
        await _chambres.BloquerNuitAsync(id, req.Date, ct);
        return NoContent();
    }

    [HttpPost("chambres/{id:guid}/debloquer-nuit")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DebloquerNuit(Guid id, [FromBody] NuitActionRequest req, CancellationToken ct)
    {
        await _chambres.DebloquerNuitAsync(id, req.Date, ct);
        return NoContent();
    }

    [HttpDelete("chambres/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SupprimerChambre(Guid id, CancellationToken ct)
    {
        await _chambres.SupprimerAsync(id, ct);
        return NoContent();
    }

    // --- Clients (activation / désactivation uniquement) ---

    [HttpGet("clients")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<ClientDto>>> ListerClients(CancellationToken ct)
    {
        var list = await _clients.ListerAsync(ct);
        return Ok(list.Select(c => new ClientDto(
            c.Id, c.Email, c.EstActif, c.Nom, c.Prenom, c.Telephone, c.Pays, c.PointsFidelite)).ToList());
    }

    [HttpGet("clients/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ClientDto>> ObtenirClient(Guid id, CancellationToken ct)
    {
        var c = await _clients.ObtenirAsync(id, ct);
        return Ok(new ClientDto(c.Id, c.Email, c.EstActif, c.Nom, c.Prenom, c.Telephone, c.Pays, c.PointsFidelite));
    }

    [HttpPut("clients/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ModifierClient(Guid id, [FromBody] ModifierClientRequest req, CancellationToken ct)
    {
        await _clients.ModifierProfilAsync(id, req.Nom, req.Prenom, req.Telephone, req.Pays, ct);
        return NoContent();
    }

    [HttpPost("clients/{id:guid}/points")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AjouterPoints(Guid id, [FromBody] AjouterPointsRequest req, CancellationToken ct)
    {
        await _clients.AjouterPointsFideliteAsync(id, req.Points, ct);
        return NoContent();
    }

    [HttpPost("clients/{id:guid}/activer")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ActiverClient(Guid id, CancellationToken ct)
    {
        await _clients.ActiverAsync(id, ct);
        return NoContent();
    }

    [HttpPost("clients/{id:guid}/desactiver")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DesactiverClient(Guid id, CancellationToken ct)
    {
        await _clients.DesactiverAsync(id, ct);
        return NoContent();
    }

    // --- Employés (activation / désactivation uniquement) ---

    [HttpGet("employes")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<EmployeDto>>> ListerEmployes(CancellationToken ct)
    {
        var list = await _employes.ListerAsync(ct);
        return Ok(list.Select(e => new EmployeDto(
            e.Id, e.Email, e.EstActif, e.Poste, e.Role, e.DateEmbauche)).ToList());
    }

    [HttpGet("employes/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<EmployeDto>> ObtenirEmploye(Guid id, CancellationToken ct)
    {
        var e = await _employes.ObtenirAsync(id, ct);
        return Ok(new EmployeDto(e.Id, e.Email, e.EstActif, e.Poste, e.Role, e.DateEmbauche));
    }

    [HttpPost("employes")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<EmployeDto>> CreerEmploye([FromBody] CreerEmployeRequest req, CancellationToken ct)
    {
        var e = await _employes.CreerAsync(req.Poste, req.Role, req.DateEmbauche, req.Email, req.MotDePasse, ct);
        return StatusCode(StatusCodes.Status201Created, new EmployeDto(
            e.Id, e.Email, e.EstActif, e.Poste, e.Role, e.DateEmbauche));
    }

    [HttpPut("employes/{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ModifierEmploye(Guid id, [FromBody] ModifierEmployeRequest req, CancellationToken ct)
    {
        await _employes.ModifierAsync(id, req.Poste, req.Role, ct);
        return NoContent();
    }

    [HttpPost("employes/{id:guid}/activer")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ActiverEmploye(Guid id, CancellationToken ct)
    {
        await _employes.ActiverAsync(id, ct);
        return NoContent();
    }

    [HttpPost("employes/{id:guid}/desactiver")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DesactiverEmploye(Guid id, CancellationToken ct)
    {
        await _employes.DesactiverAsync(id, ct);
        return NoContent();
    }

    // --- Paiements & Tableau de bord ---

    [HttpGet("paiements")]
    public async Task<ActionResult<List<PaiementListeDto>>> ListerPaiements(CancellationToken ct)
    {
        var reservations = await _reservations.RechercherAsync(ct: ct);
        var result = new List<PaiementListeDto>();
        foreach (var r in reservations)
        {
            var paiements = await _paiements.ListerParReservationAsync(r.Id, ct);
            foreach (var p in paiements)
            {
                result.Add(new PaiementListeDto(p.Id, r.Id, r.Reference, p.Montant, p.ModePaiement, p.Statut, p.DatePaiement));
            }
        }
        return Ok(result.OrderByDescending(p => p.DatePaiement).ToList());
    }

    [HttpGet("tableau-de-bord")]
    public async Task<ActionResult<TableauDeBordDto>> TableauDeBord(CancellationToken ct)
    {
        var dto = await _queries.ObtenirTableauDeBordAsync(ct: ct);
        return Ok(dto);
    }
}
