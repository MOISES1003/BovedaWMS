using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BovedaWMS.Application.Identidad;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BovedaWMS.Infrastructure.Seguridad;

public class JwtTokenService(IOptions<JwtSettings> options) : IJwtTokenService
{
    public (string Token, DateTime ExpiresAt) CrearAccessToken(UsuarioDto usuario)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.SigningKey) || settings.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey no configurada o demasiado corta (mín. 32 caracteres). " +
                "Configúrala por variable de entorno Jwt__SigningKey; nunca en el repo.");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(settings.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(JwtRegisteredClaimNames.Name, usuario.NombreCompleto),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("empresaId", usuario.EmpresaId.ToString()),
        };
        claims.AddRange(usuario.Roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
