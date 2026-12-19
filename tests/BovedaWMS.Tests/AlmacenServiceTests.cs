using BovedaWMS.Application.Almacen;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Infrastructure.Almacen;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Tests;

public class AlmacenServiceTests
{
    private static readonly Guid EmpresaAId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid EmpresaBId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private sealed class ReferenciasFalsas(bool tienePedidosAbiertos) : IReferenciasAlmacen
    {
        public Task<bool> TienePedidosAbiertosAsync(Guid almacenId, CancellationToken ct = default) =>
            Task.FromResult(tienePedidosAbiertos);
    }

    private static async Task<(BovedaWMSDbContext Db, AlmacenService Service)> CrearServicioAsync(
        IReferenciasAlmacen? referencias = null)
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-tests-{Guid.NewGuid()}")
            .Options;
        var db = new BovedaWMSDbContext(options);
        await db.Database.EnsureCreatedAsync();

        // Empresa Principal viene sembrada (1111…); se agregan A y B para aislar (R-12).
        db.Set<Empresa>().AddRange(
            new Empresa { Id = EmpresaAId, Nombre = "Empresa A", Activo = true },
            new Empresa { Id = EmpresaBId, Nombre = "Empresa B", Activo = true });
        await db.SaveChangesAsync();

        var service = new AlmacenService(
            db, referencias ?? new ReferenciasAlmacen());
        return (db, service);
    }

    [Fact]
    public async Task CrearAlmacen_SiembraZonaGeneralYUbicacionGeneral()
    {
        var (db, service) = await CrearServicioAsync();

        // CA-01: código con minúsculas/espacios se normaliza; siembra sin pasos extra.
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest(" alm-01 ", "Almacén Central", "Calle 1"), EmpresaAId);

        Assert.Equal("ALM-01", dto.Codigo);
        Assert.True(dto.Activo);

        var estructura = await service.ObtenerEstructuraAsync(EmpresaAId);
        var almacen = Assert.Single(estructura.Almacenes);
        var zona = Assert.Single(almacen.Zonas);
        Assert.Equal("General", zona.Nombre);
        var ubicacion = Assert.Single(zona.Ubicaciones);
        Assert.Equal("GENERAL", ubicacion.Codigo);
        Assert.Equal(1, db.Almacenes.Count());
    }

    [Fact]
    public async Task CrearAlmacen_CodigoDuplicadoEnLaMismaEmpresa_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", null), EmpresaAId);

        // CA-02: choque aunque difiera en mayúsculas (normalización).
        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearAlmacenAsync(
                new CrearAlmacenRequest("alm-01", "Dos", null), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("ALMACEN_CODIGO_DUPLICADO", ex.Code);

        // El mismo código en otra empresa sí es válido.
        var deB = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "De B", null), EmpresaBId);
        Assert.Equal(EmpresaBId, deB.EmpresaId);
    }

    [Fact]
    public async Task DesactivarAlmacen_ConPedidosAbiertos_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync(new ReferenciasFalsas(tienePedidosAbiertos: true));
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", null), EmpresaAId);

        // CA-03 (guarda contra IReferenciasAlmacen; pedidos reales llegan en spec-004).
        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.EditarAlmacenAsync(
                dto.Id, new EditarAlmacenRequest("ALM-01", "Uno", null, false), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("ALMACEN_CON_PEDIDOS_ABIERTOS", ex.Code);
    }

    [Fact]
    public async Task DesactivarAlmacen_SinReferencias_DesactivaSinBorrar()
    {
        var (db, service) = await CrearServicioAsync();
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", null), EmpresaAId);

        var editado = await service.EditarAlmacenAsync(
            dto.Id, new EditarAlmacenRequest("ALM-01", "Uno", null, false), EmpresaAId);

        Assert.False(editado.Activo);
        Assert.Single(db.Almacenes); // baja lógica: la fila permanece
    }

    [Fact]
    public async Task Estructura_SoloMuestraLaEmpresaDelToken()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-A", "De A", null), EmpresaAId);
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-B", "De B", null), EmpresaBId);

        // CA-05 / R-12: cada empresa solo ve lo suyo.
        var estructuraA = await service.ObtenerEstructuraAsync(EmpresaAId);
        Assert.Equal("Empresa A", estructuraA.Empresa.Nombre);
        Assert.Equal("ALM-A", Assert.Single(estructuraA.Almacenes).Codigo);

        var listadoB = await service.ListarAlmacenesAsync(EmpresaBId, null, 1, 20);
        Assert.Equal("ALM-B", Assert.Single(listadoB.Items).Codigo);
    }

    [Fact]
    public async Task ObtenerAlmacenDeOtraEmpresa_Responde404()
    {
        var (_, service) = await CrearServicioAsync();
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-A", "De A", null), EmpresaAId);

        // R-12: id ajeno se comporta como inexistente (no revela existencia).
        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.ObtenerAlmacenAsync(dto.Id, EmpresaBId));
        Assert.Equal(404, ex.HttpStatus);
    }

    [Fact]
    public async Task CrearZona_Y_Ubicacion_ValidanUnicidad()
    {
        var (_, service) = await CrearServicioAsync();
        var almacen = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", null), EmpresaAId);

        // Zona: unicidad por nombre sin distinguir mayúsculas (ya existe «General»).
        var exZona = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearZonaAsync(almacen.Id, new CrearZonaRequest("general"), EmpresaAId));
        Assert.Equal(409, exZona.HttpStatus);
        Assert.Equal("ZONA_NOMBRE_DUPLICADO", exZona.Code);

        var zona = await service.CrearZonaAsync(
            almacen.Id, new CrearZonaRequest("Picking"), EmpresaAId);
        var ubicacion = await service.CrearUbicacionAsync(
            zona.Id, new CrearUbicacionRequest(" a1-p1 "), EmpresaAId);
        Assert.Equal("A1-P1", ubicacion.Codigo);

        var exUbicacion = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearUbicacionAsync(zona.Id, new CrearUbicacionRequest("A1-P1"), EmpresaAId));
        Assert.Equal(409, exUbicacion.HttpStatus);
        Assert.Equal("UBICACION_CODIGO_DUPLICADO", exUbicacion.Code);

        // Zona en almacén ajeno → 404.
        var exAjena = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearZonaAsync(almacen.Id, new CrearZonaRequest("X"), EmpresaBId));
        Assert.Equal(404, exAjena.HttpStatus);
    }

    [Fact]
    public async Task EditarAlmacen_A_CodigoDeOtro_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", null), EmpresaAId);
        var segundo = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-02", "Dos", null), EmpresaAId);

        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.EditarAlmacenAsync(
                segundo.Id, new EditarAlmacenRequest("ALM-01", "Dos", null, true), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("ALMACEN_CODIGO_DUPLICADO", ex.Code);
    }
}
