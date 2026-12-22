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
    public void CrearAccessToken_IncluyeSubEmpresaRolSesionYExpiracion()
    {
        var empresaId = Guid.NewGuid();
        var sesionId = Guid.NewGuid();
        var usuario = new UsuarioDto(
            Guid.NewGuid(), "Ana Admin", "ana@empresa.com", empresaId,
            EmpresaPendiente: false, ["Administrador"], Activo: true);

        var (token, expiresAt, jti) = CrearServicio().CrearAccessToken(usuario, sesionId);

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal(usuario.Id.ToString(), parsed.Claims.First(c => c.Type == "sub").Value);
        Assert.Equal(empresaId.ToString(), parsed.Claims.First(c => c.Type == "empresaId").Value);
        Assert.Equal(sesionId.ToString(), parsed.Claims.First(c => c.Type == "sid").Value);
        Assert.Equal(jti, parsed.Claims.First(c => c.Type == "jti").Value);
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Administrador");
        Assert.True(expiresAt > DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, expiresAt.Kind);
    }

    [Fact]
    public void CrearAccessToken_SinEmpresa_OmiteElClaimEmpresaId()
    {
        var usuario = new UsuarioDto(
            Guid.NewGuid(), "Ana", "ana@empresa.com", EmpresaId: null,
            EmpresaPendiente: true, [], Activo: true);

        var (token, _, _) = CrearServicio().CrearAccessToken(usuario, Guid.NewGuid());

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.DoesNotContain(parsed.Claims, c => c.Type == "empresaId");
    }

    [Fact]
    public void CrearAccessToken_SinClaveConfigurada_Lanza()
    {
        var usuario = new UsuarioDto(
            Guid.NewGuid(), "Ana", "ana@empresa.com", Guid.NewGuid(),
            EmpresaPendiente: false, [], Activo: true);

        Assert.Throws<InvalidOperationException>(
            () => CrearServicio("corta").CrearAccessToken(usuario, Guid.NewGuid()));
    }
}
