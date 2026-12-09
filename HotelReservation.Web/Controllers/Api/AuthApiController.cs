using HotelReservation.Application.Auth;
using HotelReservation.Web.Models.Api;
using HotelReservation.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers.Api;

[ApiController]
[Route("api/auth")]
public sealed class AuthApiController : ControllerBase
{
    private readonly AuthService _auth;
    private readonly JwtTokenService _jwt;

    public AuthApiController(AuthService auth, JwtTokenService jwt)
    {
        _auth = auth;
        _jwt = jwt;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthLoginResponse>> Register(
        [FromBody] InscriptionClientRequest request,
        CancellationToken ct)
    {
        var result = await _auth.InscrireClientAsync(request, ct);
        var (token, expire) = _jwt.GenererToken(result);

        return StatusCode(StatusCodes.Status201Created, new AuthLoginResponse(
            token, result.Role, expire, result.UtilisateurId, result.Email, result.NomComplet));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthLoginResponse>> Login(
        [FromBody] AuthLoginRequest request,
        CancellationToken ct)
    {
        var connexion = new ConnexionRequest(request.Email, request.MotDePasse);
        AuthResultat result;

        try
        {
            result = await _auth.AuthentifierEmployeAsync(connexion, ct);
        }
        catch (UnauthorizedAccessException)
        {
            result = await _auth.AuthentifierClientAsync(connexion, ct);
        }

        var (token, expire) = _jwt.GenererToken(result);
        return Ok(new AuthLoginResponse(
            token, result.Role, expire, result.UtilisateurId, result.Email, result.NomComplet));
    }
}
