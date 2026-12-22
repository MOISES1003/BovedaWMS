using BovedaWMS.Application.Almacen;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Infrastructure.Almacen;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Tests;

/// <summary>
/// Taxonomía lógica de zonas y puntos (enmienda spec-002 2026-12-22):
/// CA-10 (asignación a varias zonas, duplicados y unicidad) y CA-11
/// (aislamiento por empresa, R-12).
/// </summary>
public class TaxonomiaServiceTests
{
    private static readonly Guid EmpresaAId = Guid.NewGuid();
    private static readonly Guid EmpresaBId = Guid.NewGuid();

    private static async Task<(BovedaWMSDbContext Db, TaxonomiaService Service)> CrearServicioAsync()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-taxonomia-tests-{Guid.NewGuid()}")
            .Options;
        var db = new BovedaWMSDbContext(options);
        await db.Database.EnsureCreatedAsync();

        db.Set<Empresa>().AddRange(
            new Empresa
            {
                Id = EmpresaAId, Nombre = "Empresa A", Ruc = "20111111111",
                Direccion = "Dirección A", Activo = true,
            },
            new Empresa
            {
                Id = EmpresaBId, Nombre = "Empresa B", Ruc = "20222222222",
                Direccion = "Dirección B", Activo = true,
            });
        await db.SaveChangesAsync();
        return (db, new TaxonomiaService(db));
    }

    [Fact]
    public async Task ZonasYPuntos_CrudDuplicadosYAsignacionAMultiplesZonas()
    {
        var (_, service) = await CrearServicioAsync();

        var picking = await service.CrearZonaAsync(
            new CrearTaxonomiaZonaRequest(" Picking "), EmpresaAId);
        Assert.Equal("Picking", picking.Nombre);

        var duplicada = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearZonaAsync(new CrearTaxonomiaZonaRequest("picking"), EmpresaAId));
        Assert.Equal(409, duplicada.HttpStatus);
        Assert.Equal("TAXONOMIA_ZONA_DUPLICADA", duplicada.Code);

        var despacho = await service.CrearZonaAsync(
            new CrearTaxonomiaZonaRequest("Despacho"), EmpresaAId);

        var punto = await service.CrearPuntoAsync(
            new CrearTaxonomiaPuntoRequest(" a1-p1 ", "Estante A1"), EmpresaAId);
        Assert.Equal("A1-P1", punto.Codigo);
        Assert.Equal("Estante A1", punto.Nombre);

        var puntoDuplicado = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.CrearPuntoAsync(new CrearTaxonomiaPuntoRequest("A1-P1", null), EmpresaAId));
        Assert.Equal(409, puntoDuplicado.HttpStatus);
        Assert.Equal("TAXONOMIA_PUNTO_DUPLICADO", puntoDuplicado.Code);

        // Un punto puede pertenecer a varias zonas (idempotente).
        await service.AsignarPuntoAZonaAsync(picking.Id, punto.Id, EmpresaAId);
        await service.AsignarPuntoAZonaAsync(picking.Id, punto.Id, EmpresaAId);
        await service.AsignarPuntoAZonaAsync(despacho.Id, punto.Id, EmpresaAId);

        var taxonomia = await service.ObtenerTaxonomiaAsync(EmpresaAId);
        Assert.Equal(2, taxonomia.Zonas.Count);
        Assert.All(taxonomia.Zonas, z => Assert.Equal(punto.Id, Assert.Single(z.Puntos).Id));
        Assert.Single(taxonomia.Puntos);

        // Quitar la asignación sin uso físico funciona.
        await service.QuitarPuntoDeZonaAsync(despacho.Id, punto.Id, EmpresaAId);
        var trasQuitar = await service.ObtenerTaxonomiaAsync(EmpresaAId);
        Assert.Empty(trasQuitar.Zonas.Single(z => z.Id == despacho.Id).Puntos);
    }

    [Fact]
    public async Task QuitarAsignacion_EnUsoPorAlmacen_Conflicto409()
    {
        var (db, service) = await CrearServicioAsync();
        var zonaTax = await service.CrearZonaAsync(
            new CrearTaxonomiaZonaRequest("Recepción"), EmpresaAId);
        var punto = await service.CrearPuntoAsync(
            new CrearTaxonomiaPuntoRequest("R-01", null), EmpresaAId);
        await service.AsignarPuntoAZonaAsync(zonaTax.Id, punto.Id, EmpresaAId);

        var almacen = new Domain.Almacen.Almacen
        {
            EmpresaId = EmpresaAId, Codigo = "ALM-01", Nombre = "Central",
            Direccion = "Av. 1", Activo = true,
        };
        db.Set<Domain.Almacen.Almacen>().Add(almacen);
        var zonaFisica = new Zona
        {
            AlmacenId = almacen.Id, TaxonomiaZonaId = zonaTax.Id, Activo = true,
        };
        db.Set<Zona>().Add(zonaFisica);
        db.Set<Ubicacion>().Add(new Ubicacion
        {
            ZonaId = zonaFisica.Id, TaxonomiaPuntoId = punto.Id, Activo = true,
        });
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.QuitarPuntoDeZonaAsync(zonaTax.Id, punto.Id, EmpresaAId));
        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("TAXONOMIA_PUNTO_EN_USO", ex.Code);
    }

    [Fact]
    public async Task Taxonomia_DeOtraEmpresa_NoSeVeNiSeReferencia()
    {
        var (_, service) = await CrearServicioAsync();
        var zonaA = await service.CrearZonaAsync(
            new CrearTaxonomiaZonaRequest("Zona A"), EmpresaAId);
        var puntoA = await service.CrearPuntoAsync(
            new CrearTaxonomiaPuntoRequest("P-A", null), EmpresaAId);
        await service.AsignarPuntoAZonaAsync(zonaA.Id, puntoA.Id, EmpresaAId);

        // CA-11 / R-12: B no ve la taxonomía de A.
        var taxonomiaB = await service.ObtenerTaxonomiaAsync(EmpresaBId);
        Assert.Empty(taxonomiaB.Zonas);
        Assert.Empty(taxonomiaB.Puntos);

        // B no puede editar ni asignar referencias de A → 404 sin revelar existencia.
        var exEditarZona = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.EditarZonaAsync(
                zonaA.Id, new EditarTaxonomiaZonaRequest("Hack", true), EmpresaBId));
        Assert.Equal(404, exEditarZona.HttpStatus);

        var exEditarPunto = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.EditarPuntoAsync(
                puntoA.Id, new EditarTaxonomiaPuntoRequest("HACK", null, true), EmpresaBId));
        Assert.Equal(404, exEditarPunto.HttpStatus);

        var exAsignar = await Assert.ThrowsAsync<AlmacenException>(() =>
            service.AsignarPuntoAZonaAsync(zonaA.Id, puntoA.Id, EmpresaBId));
        Assert.Equal(404, exAsignar.HttpStatus);
    }
}
