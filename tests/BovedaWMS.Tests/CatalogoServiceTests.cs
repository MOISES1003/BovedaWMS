using BovedaWMS.Application.Catalogo;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Infrastructure.Catalogo;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Tests;

public class CatalogoServiceTests
{
    private static readonly Guid EmpresaAId = Guid.NewGuid();
    private static readonly Guid EmpresaBId = Guid.NewGuid();
    private static readonly Guid UnidadKgId = Guid.NewGuid();
    private static readonly Guid UnidadUnId = Guid.NewGuid();
    private static readonly Guid UnidadCajaId = Guid.NewGuid();

    private static async Task<(BovedaWMSDbContext Db, CatalogoService Service)> CrearServicioAsync()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-catalogo-tests-{Guid.NewGuid()}")
            .Options;
        var db = new BovedaWMSDbContext(options);
        await db.Database.EnsureCreatedAsync();

        // Sin semillas: las empresas y configuraciones se crean por prueba (R-12).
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

        var kg = new UnidadMedida
        {
            Id = UnidadKgId, Codigo = "KG", Nombre = "Kilogramo",
            Descripcion = "Peso", AdmiteDecimales = true, DecimalesSugeridos = 3,
            CantidadMinimaSugerida = 0.001m, IncrementoSugerido = 0.001m,
        };
        var un = new UnidadMedida
        {
            Id = UnidadUnId, Codigo = "UN", Nombre = "Unidad",
            Descripcion = "Pieza", AdmiteDecimales = false, DecimalesSugeridos = 0,
            CantidadMinimaSugerida = 1m, IncrementoSugerido = 1m,
        };
        var caja = new UnidadMedida
        {
            Id = UnidadCajaId, Codigo = "CAJA", Nombre = "Caja",
            Descripcion = "Bulto", AdmiteDecimales = false, DecimalesSugeridos = 0,
            CantidadMinimaSugerida = 1m, IncrementoSugerido = 1m,
        };
        db.Set<UnidadMedida>().AddRange(kg, un, caja);

        db.Set<EmpresaUnidadMedida>().AddRange(
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaAId, UnidadMedidaId = UnidadKgId,
                Decimales = 3, CantidadMinima = 0.001m, Incremento = 0.001m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaAId, UnidadMedidaId = UnidadUnId,
                Decimales = 0, CantidadMinima = 1m, Incremento = 1m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadKgId,
                Decimales = 2, CantidadMinima = 0.5m, Incremento = 0.5m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadUnId,
                Decimales = 0, CantidadMinima = 1m, Incremento = 1m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadCajaId,
                Decimales = 0, CantidadMinima = 1m, Incremento = 1m, Activo = true,
            });
        await db.SaveChangesAsync();

        return (db, new CatalogoService(db));
    }

    private static CrearProductoRequest Producto(
        string sku = "SKU-001",
        string nombre = "Arroz Extra",
        string? descripcion = "Bolsa de 5 kg",
        Guid? unidadMedidaId = null,
        string? codigoBarras = "7501234567890",
        bool requiereLote = false) =>
        new(sku, nombre, descripcion, unidadMedidaId ?? UnidadKgId, codigoBarras, requiereLote);

    [Fact]
    public async Task CrearProducto_NormalizaYApareceEnBusqueda()
    {
        var (_, service) = await CrearServicioAsync();

        // CA-01: alta válida queda activa y visible en la búsqueda de formularios.
        var dto = await service.CrearProductoAsync(
            Producto(sku: " sku-001 ", nombre: "  Arroz Extra "), EmpresaAId);

        Assert.Equal("SKU-001", dto.Sku);
        Assert.Equal("Arroz Extra", dto.Nombre);
        Assert.Equal(UnidadKgId, dto.UnidadMedidaId);
        Assert.Equal("KG", dto.UnidadMedida);
        Assert.Equal("Kilogramo", dto.UnidadMedidaNombre);
        Assert.Equal(3, dto.Decimales);
        Assert.Equal(0.001m, dto.CantidadMinima);
        Assert.Equal(0.001m, dto.Incremento);
        Assert.Equal("7501234567890", dto.CodigoBarras);
        Assert.True(dto.Activo);

        Assert.Single(await service.BuscarProductosAsync(EmpresaAId, "arroz"));
        Assert.Single(await service.BuscarProductosAsync(EmpresaAId, "sku-0"));
        Assert.Single(await service.BuscarProductosAsync(EmpresaAId, "750123"));
    }

    [Fact]
    public async Task CrearProducto_SkuDuplicadoEnLaEmpresa_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearProductoAsync(Producto(sku: "SKU-001"), EmpresaAId);

        // CA-02: choque de SKU aunque difiera en mayúsculas/espacios.
        var ex = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.CrearProductoAsync(Producto(sku: " sku-001 "), EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("SKU_DUPLICADO", ex.Code);

        // El mismo SKU en otra empresa es válido (R-12).
        var deB = await service.CrearProductoAsync(Producto(sku: "SKU-001"), EmpresaBId);
        Assert.Equal(EmpresaBId, deB.EmpresaId);
    }

    [Fact]
    public async Task CrearLote_AsociadoAlProductoYVisible()
    {
        var (_, service) = await CrearServicioAsync();
        var producto = await service.CrearProductoAsync(
            Producto(requiereLote: true), EmpresaAId);

        // CA-03: lote con vencimiento queda asociado y visible.
        var lote = await service.CrearLoteAsync(
            producto.Id,
            new CrearLoteRequest("lote-01", new DateOnly(2026, 12, 1), new DateOnly(2027, 12, 1)),
            EmpresaAId);

        Assert.Equal("LOTE-01", lote.Codigo);
        Assert.Equal(new DateOnly(2026, 12, 1), lote.FechaElaboracion);
        Assert.Equal(new DateOnly(2027, 12, 1), lote.FechaVencimiento);
        Assert.Equal(producto.Id, lote.ProductoId);
        Assert.True(lote.Activo);

        var lotes = await service.ListarLotesAsync(producto.Id, EmpresaAId);
        Assert.Equal("LOTE-01", Assert.Single(lotes).Codigo);
    }

    [Fact]
    public async Task Lotes_CodigoUnicoPorProductoYFechasCoherentes()
    {
        var (_, service) = await CrearServicioAsync();
        var productoA = await service.CrearProductoAsync(Producto(sku: "SKU-A"), EmpresaAId);
        var productoB = await service.CrearProductoAsync(
            Producto(sku: "SKU-B", nombre: "Fideo"), EmpresaAId);

        await service.CrearLoteAsync(
            productoA.Id, new CrearLoteRequest("L-01", null, null), EmpresaAId);

        // Mismo código en el mismo producto → 409.
        var ex = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.CrearLoteAsync(
                productoA.Id, new CrearLoteRequest(" l-01 ", null, null), EmpresaAId));
        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("LOTE_CODIGO_DUPLICADO", ex.Code);

        // Mismo código en otro producto sí se permite.
        var loteB = await service.CrearLoteAsync(
            productoB.Id, new CrearLoteRequest("L-01", null, null), EmpresaAId);
        Assert.Equal("L-01", loteB.Codigo);

        // Fechas: vencimiento anterior a elaboración → 400.
        var exFecha = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.CrearLoteAsync(
                productoB.Id,
                new CrearLoteRequest("L-02", new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 1)),
                EmpresaAId));
        Assert.Equal(400, exFecha.HttpStatus);
        Assert.Equal("CATALOGO_DATOS_INVALIDOS", exFecha.Code);
    }

    [Fact]
    public async Task DesactivarProducto_NoApareceEnBusquedaDeFormulariosPeroSiEnListado()
    {
        var (_, service) = await CrearServicioAsync();
        var producto = await service.CrearProductoAsync(
            Producto(sku: "SKU-001", nombre: "Arroz Extra", codigoBarras: "750999"), EmpresaAId);

        var editado = await service.EditarProductoAsync(
            producto.Id,
            new EditarProductoRequest(
                "SKU-001", "Arroz Extra", "Bolsa de 5 kg", UnidadKgId, "750999", false, false),
            EmpresaAId);

        Assert.False(editado.Activo);

        // CA-04: desactivado no sale en búsquedas de formularios (solo activos)…
        Assert.Empty(await service.BuscarProductosAsync(EmpresaAId, "SKU-001"));
        Assert.Empty(await service.BuscarProductosAsync(EmpresaAId, "750999"));
        Assert.Empty(await service.BuscarProductosAsync(EmpresaAId, "arroz"));

        // …pero sí en el listado de administración.
        var listado = await service.ListarProductosAsync(EmpresaAId, "arroz", null, 1, 20);
        Assert.Single(listado.Items);
        Assert.False(listado.Items[0].Activo);

        // Baja lógica: la fila permanece.
        var enBd = await service.ObtenerProductoAsync(producto.Id, EmpresaAId);
        Assert.False(enBd.Activo);
    }

    [Fact]
    public async Task EditarProducto_SkuDeOtro_Conflicto409()
    {
        var (_, service) = await CrearServicioAsync();
        await service.CrearProductoAsync(Producto(sku: "SKU-001"), EmpresaAId);
        var segundo = await service.CrearProductoAsync(
            Producto(sku: "SKU-002", nombre: "Fideo"), EmpresaAId);

        var ex = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.EditarProductoAsync(
                segundo.Id,
                new EditarProductoRequest(
                    "SKU-001", "Fideo", null, UnidadKgId, null, false, true),
                EmpresaAId));

        Assert.Equal(409, ex.HttpStatus);
        Assert.Equal("SKU_DUPLICADO", ex.Code);
    }

    [Fact]
    public async Task ProductosDeOtraEmpresa_SeComportanComo404()
    {
        var (_, service) = await CrearServicioAsync();
        var deA = await service.CrearProductoAsync(Producto(sku: "SKU-A"), EmpresaAId);
        var loteDeA = await service.CrearLoteAsync(
            deA.Id, new CrearLoteRequest("L-01", null, null), EmpresaAId);

        // R-12: ni lectura, ni edición, ni lotes de otra empresa.
        var exObtener = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.ObtenerProductoAsync(deA.Id, EmpresaBId));
        Assert.Equal(404, exObtener.HttpStatus);

        var exLotes = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.ListarLotesAsync(deA.Id, EmpresaBId));
        Assert.Equal(404, exLotes.HttpStatus);

        var exEditar = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.EditarProductoAsync(
                deA.Id,
                new EditarProductoRequest("SKU-A", "X", null, UnidadKgId, null, false, false),
                EmpresaBId));
        Assert.Equal(404, exEditar.HttpStatus);

        var exEditarLote = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.EditarLoteAsync(
                loteDeA.Id, new EditarLoteRequest("L-01", null, null, false), EmpresaBId));
        Assert.Equal(404, exEditarLote.HttpStatus);

        // La búsqueda de B no ve productos de A.
        Assert.Empty(await service.BuscarProductosAsync(EmpresaBId, "SKU-A"));
    }

    [Fact]
    public async Task Productos_UsanLaConfiguracionDeUnidadDeSuPropiaEmpresa()
    {
        var (_, service) = await CrearServicioAsync();

        // CA-07: misma unidad maestra, configuración distinta por empresa.
        var deA = await service.CrearProductoAsync(Producto(sku: "SKU-A"), EmpresaAId);
        var deB = await service.CrearProductoAsync(Producto(sku: "SKU-B"), EmpresaBId);
        Assert.Equal(3, deA.Decimales);
        Assert.Equal(0.001m, deA.CantidadMinima);
        Assert.Equal(2, deB.Decimales);
        Assert.Equal(0.5m, deB.CantidadMinima);

        // Unidad maestra no configurada en la empresa → 400 (R-12).
        var exNoConfigurada = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.CrearProductoAsync(
                Producto(sku: "SKU-A2", unidadMedidaId: UnidadCajaId), EmpresaAId));
        Assert.Equal(400, exNoConfigurada.HttpStatus);

        // Unidad de la otra empresa no se puede editar en esta → 400.
        var productoA = await service.CrearProductoAsync(
            Producto(sku: "SKU-A3", nombre: "Fideo"), EmpresaAId);
        var exEditar = await Assert.ThrowsAsync<CatalogoException>(() =>
            service.EditarProductoAsync(
                productoA.Id,
                new EditarProductoRequest("SKU-A3", "Fideo", null, UnidadCajaId, null, false, true),
                EmpresaAId));
        Assert.Equal(400, exEditar.HttpStatus);
    }

    [Fact]
    public async Task EditarLote_ActualizaFechasYDesactiva()
    {
        var (_, service) = await CrearServicioAsync();
        var producto = await service.CrearProductoAsync(
            Producto(requiereLote: true), EmpresaAId);
        var lote = await service.CrearLoteAsync(
            producto.Id, new CrearLoteRequest("L-01", null, null), EmpresaAId);

        var editado = await service.EditarLoteAsync(
            lote.Id,
            new EditarLoteRequest("L-01", new DateOnly(2026, 12, 1), new DateOnly(2027, 6, 1), false),
            EmpresaAId);

        Assert.Equal(new DateOnly(2026, 12, 1), editado.FechaElaboracion);
        Assert.Equal(new DateOnly(2027, 6, 1), editado.FechaVencimiento);
        Assert.False(editado.Activo);
    }
}
