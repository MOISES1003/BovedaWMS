using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Infrastructure.Seguridad;
using Microsoft.Extensions.Options;

namespace BovedaWMS.Tests;

public class JwtTokenServiceTests
{
    private static JwtTokenService CrearServicio(string signingKey = "clave-de-pruebas-local-0123456789abcdef") =>
        new(Options.Create(new JwtSettings
        {
            SigningKey = signingKey,
            Issuer = "BovedaWMS",
            Audience = "BovedaWMS.Frontend",
            AccessTokenMinutes = 60,
        }));

    [Fact]
    public void CrearAccessToken_IncluyeSubEmpresaRolYExpiracion()
    {
        var empresaId = Guid.NewGuid();
        var usuario = new UsuarioDto(
            Guid.NewGuid(), "Ana Admin", "ana@empresa.com", empresaId,
            ["Administrador"], Activo: true);

        var (token, expiresAt) = CrearServicio().CrearAccessToken(usuario);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(usuario.Id.ToString(), parsed.Claims.First(c => c.Type == "sub").Value);
        Assert.Equal(empresaId.ToString(), parsed.Claims.First(c => c.Type == "empresaId").Value);
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Administrador");
        Assert.True(expiresAt > DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, expiresAt.Kind);
    }

    [Fact]
    public void CrearAccessToken_SinClaveConfigurada_Lanza()
    {
        var usuario = new UsuarioDto(Guid.NewGuid(), "Ana", "ana@empresa.com", Guid.NewGuid(), [], Activo: true);

        Assert.Throws<InvalidOperationException>(() => CrearServicio("corta").CrearAccessToken(usuario));
    }
}
