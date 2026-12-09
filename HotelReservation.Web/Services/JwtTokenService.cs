using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HotelReservation.Application.Auth;
using Microsoft.IdentityModel.Tokens;

namespace HotelReservation.Web.Services;

public sealed class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "StayFlow";
    public string Audience { get; set; } = "StayFlow.Api";
    public int ExpirationMinutes { get; set; } = 120;
}

public sealed class JwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(JwtOptions options)
    {
        _options = options;
    }

    public (string Token, DateTime ExpireLeUtc) GenererToken(AuthResultat auth)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expire = DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, auth.UtilisateurId.ToString()),
            new Claim(ClaimTypes.NameIdentifier, auth.UtilisateurId.ToString()),
            new Claim(ClaimTypes.Email, auth.Email),
            new Claim(ClaimTypes.Role, auth.Role),
            new Claim(ClaimTypes.Name, auth.NomComplet),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expire,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expire);
    }
}
