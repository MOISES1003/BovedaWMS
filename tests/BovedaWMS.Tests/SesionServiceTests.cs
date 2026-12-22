using System.IdentityModel.Tokens.Jwt;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using BovedaWMS.Infrastructure.Seguridad;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BovedaWMS.Tests;

public class SesionServiceTests
{
    private static (BovedaWMSDbContext Db, SesionService Service, UserManager<UsuarioApp> Users) CrearServicio()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-sesion-tests-{Guid.NewGuid()}")
            .Options;
        var db = new BovedaWMSDbContext(options);
        db.Database.EnsureCreated();

        var users = new UserManager<UsuarioApp>(
            new UserStore<UsuarioApp, IdentityRole<Guid>, BovedaWMSDbContext, Guid>(db),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<UsuarioApp>(),
            [],
            [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<UsuarioApp>>.Instance);

        var jwt = new JwtTokenService(Options.Create(new JwtSettings
        {
            SigningKey = "clave-de-pruebas-sesion-0123456789abcdef",
            AccessTokenMinutes = 60,
        }));

        var service = new SesionService(
            db, jwt, users,
            Options.Create(new JwtSettings { AccessTokenMinutes = 60 }),
            NullLogger<SesionService>.Instance);

        return (db, service, users);
    }

    private static async Task<UsuarioDto> CrearUsuarioAsync(
        UserManager<UsuarioApp> users, Guid? empresaId = null)
    {
        var user = new UsuarioApp
        {
            UserName = $"ana-{Guid.NewGuid():N}@empresa.com",
            Email = $"ana-{Guid.NewGuid():N}@empresa.com",
            NombreCompleto = "Ana Admin",
            EmpresaId = empresaId,
            Activo = true,
        };
        var result = await users.CreateAsync(user);
        Assert.True(result.Succeeded);
        return new UsuarioDto(
            user.Id, user.NombreCompleto, user.Email!, user.EmpresaId,
            user.EmpresaId is null, [], user.Activo);
    }

    private static string LeerJti(string token) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token).Claims
            .First(c => c.Type == "jti").Value;

    [Fact]
    public async Task Crear_EmiteTokenYRegistraSesionConUnToken()
    {
        var (db, service, users) = CrearServicio();
        var usuario = await CrearUsuarioAsync(users);

        var emitida = await service.CrearAsync(usuario);

        Assert.False(string.IsNullOrWhiteSpace(emitida.Token));
        Assert.NotEqual(Guid.Empty, emitida.SesionId);
        Assert.True(emitida.ExpiraEn > DateTime.UtcNow);

        var sesion = db.SesionesUsuario.Single(s => s.Id == emitida.SesionId);
        Assert.Equal(usuario.Id, sesion.UsuarioId);
        Assert.Null(sesion.RevocadoEn);
        Assert.Single(db.SesionesToken.Where(t => t.SesionId == sesion.Id));
    }

    [Fact]
    public async Task Renovar_RotaElTokenYExtiendeActividad()
    {
        var (db, service, users) = CrearServicio();
        var usuario = await CrearUsuarioAsync(users);
        var emitida = await service.CrearAsync(usuario);

        var renovada = await service.RenovarAsync(
            emitida.SesionId, LeerJti(emitida.Token), usuario.Id, usuario.EmpresaId);

        Assert.NotEqual(emitida.Token, renovada.Token);
        Assert.Equal(emitida.SesionId, renovada.SesionId);
        Assert.Equal(2, db.SesionesToken.Count(t => t.SesionId == emitida.SesionId));

        // Un token recién emitido dentro de la ventana sigue siendo aceptable
        // (peticiones concurrentes o respuestas en otro orden) y vuelve a rotar.
        var desdeAnterior = await service.RenovarAsync(
            emitida.SesionId, LeerJti(emitida.Token), usuario.Id, usuario.EmpresaId);
        Assert.NotEqual(renovada.Token, desdeAnterior.Token);
    }

    [Fact]
    public async Task Renovar_TokenDesconocido_LanzaSesionInvalida()
    {
        var (_, service, users) = CrearServicio();
        var usuario = await CrearUsuarioAsync(users);
        var emitida = await service.CrearAsync(usuario);

        var ex = await Assert.ThrowsAsync<AuthException>(() =>
            service.RenovarAsync(emitida.SesionId, Guid.NewGuid().ToString(), usuario.Id, null));
        Assert.Equal("SESION_INVALIDA", ex.Code);
    }

    [Fact]
    public async Task Renovar_SesionInactiva_ExpiraYRevoca()
    {
        var (db, service, users) = CrearServicio();
        var usuario = await CrearUsuarioAsync(users);
        var emitida = await service.CrearAsync(usuario);

        var sesion = db.SesionesUsuario.Single(s => s.Id == emitida.SesionId);
        sesion.UltimaActividadEn = DateTime.UtcNow.AddHours(-2);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AuthException>(() =>
            service.RenovarAsync(emitida.SesionId, LeerJti(emitida.Token), usuario.Id, null));
        Assert.Equal("SESION_EXPIRADA", ex.Code);

        var revocada = db.SesionesUsuario.Single(s => s.Id == emitida.SesionId);
        Assert.NotNull(revocada.RevocadoEn);
    }

    [Fact]
    public async Task RevocarTodas_ImpideRenovarCualquierSesion()
    {
        var (_, service, users) = CrearServicio();
        var usuario = await CrearUsuarioAsync(users);
        var emitida = await service.CrearAsync(usuario);

        await service.RevocarTodasAsync(usuario.Id);

        var ex = await Assert.ThrowsAsync<AuthException>(() =>
            service.RenovarAsync(emitida.SesionId, LeerJti(emitida.Token), usuario.Id, null));
        Assert.Equal("SESION_INVALIDA", ex.Code);
    }

    [Fact]
    public async Task Crear_UsaLaInactividadConfiguradaDeLaEmpresa()
    {
        var (db, service, users) = CrearServicio();
        var empresa = new Empresa
        {
            Nombre = "Empresa Prueba",
            Ruc = "20123456789",
            Direccion = "Av. Prueba 123",
            MinutosInactividadSesion = 15,
        };
        db.Set<Empresa>().Add(empresa);
        await db.SaveChangesAsync();

        var usuario = await CrearUsuarioAsync(users, empresa.Id);
        var antes = DateTime.UtcNow;
        var emitida = await service.CrearAsync(usuario);

        // La sesión caduca a los 15 min de inactividad, aunque el JWT dure 60.
        Assert.InRange(emitida.ExpiraEn, antes.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
    }
}
