using BovedaWMS.Application.Identidad;
using BovedaWMS.Infrastructure.Persistencia;
using BovedaWMS.Infrastructure.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BovedaWMS.Tests;

public class RefreshTokenServiceTests
{
    private static (BovedaWMSDbContext Db, RefreshTokenService Service) CrearServicio()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-tests-{Guid.NewGuid()}")
            .Options;
        var db = new BovedaWMSDbContext(options);
        db.Database.EnsureCreated();

        var service = new RefreshTokenService(
            db,
            Options.Create(new JwtSettings { RefreshTokenDays = 7 }));
        return (db, service);
    }

    [Fact]
    public async Task Rotar_EmiteNuevoYReusarElViejoRevocaLaCadena()
    {
        var (_, service) = CrearServicio();
        var usuarioId = Guid.NewGuid();
        var empresaId = Guid.NewGuid();

        var (_, rawViejo) = await service.CrearAsync(usuarioId, empresaId);
        var rotacion = await service.RotarAsync(rawViejo);

        Assert.NotEqual(rawViejo, rotacion.RawNuevo);
        Assert.Equal(usuarioId, rotacion.NuevaSesion.UsuarioId);

        // CA-04: reutilizar el token ya rotado invalida también el nuevo.
        await Assert.ThrowsAsync<AuthException>(() => service.RotarAsync(rawViejo));
        await Assert.ThrowsAsync<AuthException>(() => service.RotarAsync(rotacion.RawNuevo));
    }

    [Fact]
    public async Task Rotar_TokenExpirado_LanzaSesionInvalida()
    {
        var (db, service) = CrearServicio();
        var (_, raw) = await service.CrearAsync(Guid.NewGuid(), Guid.NewGuid());

        var sesion = db.SesionesRefresco.Single();
        sesion.ExpiraEn = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<AuthException>(() => service.RotarAsync(raw));
    }

    [Fact]
    public async Task RevocarTodos_DejaSinSesionesUtilizables()
    {
        var (_, service) = CrearServicio();
        var usuarioId = Guid.NewGuid();
        var (_, raw) = await service.CrearAsync(usuarioId, Guid.NewGuid());

        await service.RevocarTodosAsync(usuarioId);

        await Assert.ThrowsAsync<AuthException>(() => service.RotarAsync(raw));
    }
}
