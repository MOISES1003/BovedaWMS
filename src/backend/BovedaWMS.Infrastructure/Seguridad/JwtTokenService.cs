using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Comun;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BovedaWMS.Infrastructure.Seguridad;

public class JwtTokenService(IOptions<JwtSettings> options) : IJwtTokenService
{
    public (string Token, DateTime ExpiresAt, string Jti) CrearAccessToken(UsuarioDto usuario, Guid sesionId)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.SigningKey) || settings.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey no configurada o demasiado corta (mín. 32 caracteres). " +
                "Configúrala por variable de entorno Jwt__SigningKey; nunca en el repo.");
        }

        var expiresAt = DateTime.UtcNow.AddMinutes(settings.AccessTokenMinutes);
        var jti = Identificador.Nuevo().ToString();
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(JwtRegisteredClaimNames.Name, usuario.NombreCompleto),
            new(JwtRegisteredClaimNames.Jti, jti),
            // sid = sesión en servidor (tabla sesiones_usuario, ADR-0007).
            new(JwtRegisteredClaimNames.Sid, sesionId.ToString()),
        };
        // Sin empresa (onboarding pendiente) el claim no existe: los endpoints
        // internos responden 403 EMPRESA_PENDIENTE hasta registrarla (R-12).
        if (usuario.EmpresaId is { } empresaId)
            claims.Add(new Claim("empresaId", empresaId.ToString()));
        claims.AddRange(usuario.Roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var token = new JwtSecurityToken(
            issuer: settings.Issuer,
            audience: settings.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey)),
                SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt, jti);
    }
}
