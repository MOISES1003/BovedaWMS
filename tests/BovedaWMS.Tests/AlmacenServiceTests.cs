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

        // Sin semillas: cada prueba crea las empresas que necesita (R-12).
        db.Set<Empresa>().AddRange(
            new Empresa
            {
                Id = EmpresaAId,
                Nombre = "Empresa A",
                Ruc = "20111111111",
                Direccion = "Dirección A",
                Activo = true,
            },
            new Empresa
            {
                Id = EmpresaBId,
                Nombre = "Empresa B",
                Ruc = "20222222222",
                Direccion = "Dirección B",
                Activo = true,
            });
        await db.SaveChangesAsync();

        var service = new AlmacenService(
            db, referencias ?? new ReferenciasAlmacen(db));
        return (db, service);
    }

    [Fact]
    public async Task CrearAlmacen_GuardaDireccionYSinZonasNiPuntosAutomaticos()
    {
        var (db, service) = await CrearServicioAsync();

        // Enmienda spec-002 (2026-12-21): código normalizado, dirección obligatoria
        // y sin siembra automática de zonas/puntos de almacenaje.
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest(" alm-01 ", "Almacén Central", "  Av. Prueba 123  "), EmpresaAId);

        Assert.Equal("ALM-01", dto.Codigo);
        Assert.Equal("Av. Prueba 123", dto.Direccion);
        Assert.True(dto.Activo);

        var estructura = await service.ObtenerEstructuraAsync(EmpresaAId);
        var almacen = Assert.Single(estructura.Almacenes);
        Assert.Equal("Av. Prueba 123", almacen.Direccion);
        Assert.Empty(almacen.Zonas);
        Assert.Empty(db.Set<Zona>());
        Assert.Empty(db.Set<Ubicacion>());
        Assert.Equal(1, db.Almacenes.Count());
    }

    [Fact]
    public async Task CrearAlmacen_SinDireccion_EsInvalido400()
    {
        var (_, service) = await CrearServicioAsync();

        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearAlmacenAsync(
                new CrearAlmacenRequest("ALM-01", "Uno", "   "), EmpresaAId));

        Assert.Equal(400, ex.HttpStatus);
        Assert.Equal("DATOS_INVALIDOS", ex.Code);
    }

    [Fact]
    public async Task CrearAlmacen_CodigoDuplicadoEnLaMismaEmpresa_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123"), EmpresaAId);

        // CA-02: choque aunque difiera en mayúsculas (normalización).
        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearAlmacenAsync(
                new CrearAlmacenRequest("alm-01", "Dos", "Av. Prueba 456"), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("ALMACEN_CODIGO_DUPLICADO", ex.Code);

        // El mismo código en otra empresa sí es válido.
        var deB = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "De B", "Av. B 123"), EmpresaBId);
        Assert.Equal(EmpresaBId, deB.EmpresaId);
    }

    [Fact]
    public async Task DesactivarAlmacen_ConPedidosAbiertos_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync(new ReferenciasFalsas(tienePedidosAbiertos: true));
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123"), EmpresaAId);

        // CA-03 (guarda contra IReferenciasAlmacen; pedidos reales llegan en spec-004).
        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.EditarAlmacenAsync(
                dto.Id, new EditarAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123", false), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("ALMACEN_CON_PEDIDOS_ABIERTOS", ex.Code);
    }

    [Fact]
    public async Task DesactivarAlmacen_SinReferencias_DesactivaSinBorrar()
    {
        var (db, service) = await CrearServicioAsync();
        var dto = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123"), EmpresaAId);

        var editado = await service.EditarAlmacenAsync(
            dto.Id, new EditarAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123", false), EmpresaAId);

        Assert.False(editado.Activo);
        Assert.Single(db.Almacenes); // baja lógica: la fila permanece
    }

    [Fact]
    public async Task Estructura_SoloMuestraLaEmpresaDelToken()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-A", "De A", "Av. A 123"), EmpresaAId);
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-B", "De B", "Av. B 123"), EmpresaBId);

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
            new CrearAlmacenRequest("ALM-A", "De A", "Av. A 123"), EmpresaAId);

        // R-12: id ajeno se comporta como inexistente (no revela existencia).
        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.ObtenerAlmacenAsync(dto.Id, EmpresaBId));
        Assert.Equal(404, ex.HttpStatus);
    }

    [Fact]
    public async Task CrearZona_Y_Ubicacion_DesdeTaxonomia_ValidanReglasYDuplicados()
    {
        var (db, service) = await CrearServicioAsync();
        var almacen = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123"), EmpresaAId);

        // Enmienda 2026-12-22: la estructura física referencia la taxonomía.
        var zonaTax = new TaxonomiaZona { EmpresaId = EmpresaAId, Nombre = "Picking" };
        var zonaOtra = new TaxonomiaZona { EmpresaId = EmpresaAId, Nombre = "Despacho" };
        var punto = new TaxonomiaPunto { EmpresaId = EmpresaAId, Codigo = "A1-P1" };
        var puntoFuera = new TaxonomiaPunto { EmpresaId = EmpresaAId, Codigo = "B2-P2" };
        db.Set<TaxonomiaZona>().AddRange(zonaTax, zonaOtra);
        db.Set<TaxonomiaPunto>().AddRange(punto, puntoFuera);
        db.Set<TaxonomiaZonaPunto>().Add(new TaxonomiaZonaPunto
        {
            TaxonomiaZonaId = zonaTax.Id,
            TaxonomiaPuntoId = punto.Id,
        });
        await db.SaveChangesAsync();

        var zona = await service.CrearZonaAsync(
            almacen.Id, new CrearZonaRequest(zonaTax.Id), EmpresaAId);
        Assert.Equal("Picking", zona.Nombre);

        var exZona = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearZonaAsync(almacen.Id, new CrearZonaRequest(zonaTax.Id), EmpresaAId));
        Assert.Equal(409, exZona.HttpStatus);
        Assert.Equal("ZONA_TAXONOMIA_DUPLICADA", exZona.Code);

        var ubicacion = await service.CrearUbicacionAsync(
            zona.Id, new CrearUbicacionRequest(punto.Id), EmpresaAId);
        Assert.Equal("A1-P1", ubicacion.Codigo);
        Assert.Equal(punto.Id, ubicacion.TaxonomiaPuntoId);

        var exUbicacion = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearUbicacionAsync(zona.Id, new CrearUbicacionRequest(punto.Id), EmpresaAId));
        Assert.Equal(409, exUbicacion.HttpStatus);
        Assert.Equal("UBICACION_TAXONOMIA_DUPLICADA", exUbicacion.Code);

        // Punto no asignado a la zona de taxonomía de la zona física → 400.
        var exFuera = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearUbicacionAsync(zona.Id, new CrearUbicacionRequest(puntoFuera.Id), EmpresaAId));
        Assert.Equal(400, exFuera.HttpStatus);
        Assert.Equal("UBICACION_PUNTO_FUERA_DE_ZONA", exFuera.Code);

        // Zona en almacén ajeno → 404.
        var exAjena = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearZonaAsync(almacen.Id, new CrearZonaRequest(zonaOtra.Id), EmpresaBId));
        Assert.Equal(404, exAjena.HttpStatus);
    }

    [Fact]
    public async Task EditarAlmacen_A_CodigoDeOtro_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-01", "Uno", "Av. Prueba 123"), EmpresaAId);
        var segundo = await service.CrearAlmacenAsync(
            new CrearAlmacenRequest("ALM-02", "Dos", "Av. Prueba 456"), EmpresaAId);

        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.EditarAlmacenAsync(
                segundo.Id, new EditarAlmacenRequest("ALM-01", "Dos", "Av. Prueba 456", true), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("ALMACEN_CODIGO_DUPLICADO", ex.Code);
    }
}
