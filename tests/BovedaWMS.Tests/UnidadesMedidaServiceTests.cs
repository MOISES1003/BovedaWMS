using BovedaWMS.Application.Catalogo;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Infrastructure.Catalogo;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Tests;

/// <summary>
/// Unidades de medida maestras y configuración por empresa (ADR-0009):
/// CA-06 (reglas de configuración) y CA-07 (aislamiento y configuración
/// propia por empresa).
/// </summary>
public class UnidadesMedidaServiceTests
{
    private static readonly Guid EmpresaAId = Guid.NewGuid();
    private static readonly Guid EmpresaBId = Guid.NewGuid();
    private static readonly Guid UnidadKgId = Guid.NewGuid();
    private static readonly Guid UnidadUnId = Guid.NewGuid();

    private static async Task<(BovedaWMSDbContext Db, UnidadesMedidaService Service)> CrearServicioAsync()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-unidades-tests-{Guid.NewGuid()}")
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
        db.Set<UnidadMedida>().AddRange(
            new UnidadMedida
            {
                Id = UnidadKgId, Codigo = "KG", Nombre = "Kilogramo",
                Descripcion = "Peso en kilogramos", AdmiteDecimales = true,
                DecimalesSugeridos = 3, CantidadMinimaSugerida = 0.001m,
                IncrementoSugerido = 0.001m,
            },
            new UnidadMedida
            {
                Id = UnidadUnId, Codigo = "UN", Nombre = "Unidad",
                Descripcion = "Piezas enteras", AdmiteDecimales = false,
                DecimalesSugeridos = 0, CantidadMinimaSugerida = 1m,
                IncrementoSugerido = 1m,
            });
        await db.SaveChangesAsync();
        return (db, new UnidadesMedidaService(db));
    }

    [Fact]
    public async Task ConfigurarUnidad_ValidaReglasYGuardaPorEmpresa()
    {
        var (_, service) = await CrearServicioAsync();

        // CA-06: configuración válida persiste en la empresa.
        var config = await service.ConfigurarAsync(
            UnidadKgId,
            new ConfigurarUnidadMedidaRequest(2, 0.25m, 0.25m, null),
            EmpresaAId);
        Assert.Equal(2, config.Decimales);
        Assert.Equal(0.25m, config.CantidadMinima);
        Assert.Equal(0.25m, config.Incremento);
        Assert.True(config.Activo);
        Assert.Equal("KG", config.Codigo);

        var listadoA = await service.ListarEmpresaAsync(EmpresaAId);
        Assert.Single(listadoA);
        // Otra empresa no ve la configuración de A (R-12).
        Assert.Empty(await service.ListarEmpresaAsync(EmpresaBId));

        // Maestro global accesible con guía y recomendaciones.
        var maestras = await service.ListarMaestrasAsync();
        Assert.Equal(2, maestras.Count);
        Assert.Contains(maestras, m => m.Codigo == "KG" && m.Descripcion.Contains("Peso"));

        // Reglas inválidas → 400 UNIDAD_DATOS_INVALIDOS.
        async Task Invalidar(Guid unidadId, int decimales, decimal minimo, decimal incremento)
        {
            var ex = await Assert.ThrowsAsync<CatalogoException>(() =>
                service.ConfigurarAsync(
                    unidadId,
                    new ConfigurarUnidadMedidaRequest(decimales, minimo, incremento, true),
                    EmpresaAId));
            Assert.Equal(400, ex.HttpStatus);
            Assert.Equal("UNIDAD_DATOS_INVALIDOS", ex.Code);
        }

        await Invalidar(UnidadKgId, 4, 0.25m, 0.25m);      // más de 3 decimales
        await Invalidar(UnidadKgId, -1, 0.25m, 0.25m);     // negativo
        await Invalidar(UnidadKgId, 2, 0m, 0.25m);         // mínimo <= 0
        await Invalidar(UnidadKgId, 2, 0.25m, 0m);         // incremento <= 0
        await Invalidar(UnidadKgId, 1, 0.25m, 0.5m);       // mínimo con más decimales
        await Invalidar(UnidadKgId, 1, 0.5m, 0.25m);       // incremento con más decimales
        await Invalidar(UnidadUnId, 1, 1m, 1m);            // entera con decimales

        var entera = await service.ConfigurarAsync(
            UnidadUnId,
            new ConfigurarUnidadMedidaRequest(0, 2m, 2m, null),
            EmpresaAId);
        Assert.Equal(0, entera.Decimales);
        Assert.Equal(2m, entera.Incremento);
    }

    [Fact]
    public async Task DesactivarUnidad_EnUsoPorProductoActivo_Conflicto409()
    {
        var (db, service) = await CrearServicioAsync();
        await service.ConfigurarAsync(
            UnidadUnId,
            new ConfigurarUnidadMedidaRequest(0, 1m, 1m, null),
            EmpresaAId);

        db.Set<Producto>().Add(new Producto
        {
            EmpresaId = EmpresaAId, Sku = "SKU-1", Nombre = "Producto",
            UnidadMedidaId = UnidadUnId, Activo = true,
        });
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.ConfigurarAsync(
                UnidadUnId,
                new ConfigurarUnidadMedidaRequest(0, 1m, 1m, false),
                EmpresaAId));
        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("UNIDAD_EN_USO", ex.Code);

        // Si el producto se desactiva, la unidad puede darse de baja lógica.
        var producto = await db.Set<Producto>().FirstAsync();
        producto.Activo = false;
        await db.SaveChangesAsync();

        var desactivada = await service.ConfigurarAsync(
            UnidadUnId,
            new ConfigurarUnidadMedidaRequest(0, 1m, 1m, false),
            EmpresaAId);
        Assert.False(desactivada.Activo);
    }

    [Fact]
    public async Task ConfigurarUnidad_Inexistente_Responde404()
    {
        var (_, service) = await CrearServicioAsync();

        var ex = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.ConfigurarAsync(
                Guid.NewGuid(),
                new ConfigurarUnidadMedidaRequest(0, 1m, 1m, true),
                EmpresaAId));
        Assert.Equal(404, ex.HttpStatus);
    }
}
