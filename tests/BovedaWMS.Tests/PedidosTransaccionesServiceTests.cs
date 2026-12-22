using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Domain.Trazabilidad;
using BovedaWMS.Infrastructure.Almacen;
using BovedaWMS.Infrastructure.Pedidos;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using AlmacenEntidad = BovedaWMS.Domain.Almacen.Almacen;

namespace BovedaWMS.Tests;

/// <summary>
/// Servicio de transiciones y línea de tiempo (spec-005, T2): CA-01 a
/// CA-04, CA-07 y CA-05.
/// </summary>
public class PedidosTransaccionesServiceTests
{
    private static readonly Guid EmpresaAId = Guid.NewGuid();
    private static readonly Guid EmpresaBId = Guid.NewGuid();
    private static readonly Guid AlmacenAId = Guid.NewGuid();
    private static readonly Guid AlmacenBId = Guid.NewGuid();
    private static readonly Guid ClienteAId = Guid.NewGuid();
    private static readonly Guid Producto1Id = Guid.NewGuid();
    private static readonly Guid Producto2Id = Guid.NewGuid();
    private static readonly Guid ProductoInactivoId = Guid.NewGuid();
    private static readonly Guid ProductoBId = Guid.NewGuid();
    private static readonly Guid Producto3Id = Guid.NewGuid();
    private static readonly Guid UsuarioId = Guid.NewGuid();
    private static readonly Guid UnidadKgId = Guid.NewGuid();
    private static readonly Guid UnidadUnId = Guid.NewGuid();
    private static readonly Guid UnidadCajaId = Guid.NewGuid();

    private static async Task<(BovedaWMSDbContext Db, PedidosService Service)> CrearServicioAsync()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-pedidos-transiciones-tests-{Guid.NewGuid()}")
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

        db.Set<AlmacenEntidad>().AddRange(
            new AlmacenEntidad
            {
                Id = AlmacenAId, EmpresaId = EmpresaAId, Codigo = "ALM-A",
                Nombre = "Almacén A", Direccion = "Av. A 1", Activo = true,
            },
            new AlmacenEntidad
            {
                Id = AlmacenBId, EmpresaId = EmpresaBId, Codigo = "ALM-B",
                Nombre = "Almacén B", Direccion = "Av. B 1", Activo = true,
            });
        await db.SaveChangesAsync();

        db.Set<UnidadMedida>().AddRange(
            new UnidadMedida
            {
                Id = UnidadKgId, Codigo = "KG", Nombre = "Kilogramo",
                Descripcion = "Peso", AdmiteDecimales = true, DecimalesSugeridos = 1,
                CantidadMinimaSugerida = 0.5m, IncrementoSugerido = 0.5m,
            },
            new UnidadMedida
            {
                Id = UnidadUnId, Codigo = "UN", Nombre = "Unidad",
                Descripcion = "Pieza", AdmiteDecimales = false, DecimalesSugeridos = 0,
                CantidadMinimaSugerida = 1, IncrementoSugerido = 1,
            },
            new UnidadMedida
            {
                Id = UnidadCajaId, Codigo = "CAJA", Nombre = "Caja",
                Descripcion = "Bulto", AdmiteDecimales = false, DecimalesSugeridos = 0,
                CantidadMinimaSugerida = 1, IncrementoSugerido = 2,
            });
        db.Set<EmpresaUnidadMedida>().AddRange(
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaAId, UnidadMedidaId = UnidadKgId,
                Decimales = 1, CantidadMinima = 0.5m, Incremento = 0.5m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaAId, UnidadMedidaId = UnidadUnId,
                Decimales = 0, CantidadMinima = 1, Incremento = 1, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaAId, UnidadMedidaId = UnidadCajaId,
                Decimales = 0, CantidadMinima = 1, Incremento = 2, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadKgId,
                Decimales = 1, CantidadMinima = 0.5m, Incremento = 0.5m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadUnId,
                Decimales = 0, CantidadMinima = 1, Incremento = 1, Activo = true,
            });
        await db.SaveChangesAsync();

        db.Set<Cliente>().Add(new Cliente
        {
            Id = ClienteAId, EmpresaId = EmpresaAId, Tipo = "empresa",
            Nombre = "Cliente A",
        });
        db.Set<Producto>().AddRange(
            new Producto
            {
                Id = Producto1Id, EmpresaId = EmpresaAId, Sku = "SKU-001",
                Nombre = "Arroz", UnidadMedidaId = UnidadKgId, Activo = true,
            },
            new Producto
            {
                Id = Producto2Id, EmpresaId = EmpresaAId, Sku = "SKU-002",
                Nombre = "Fideo", UnidadMedidaId = UnidadKgId, Activo = true,
            },
            new Producto
            {
                Id = Producto3Id, EmpresaId = EmpresaAId, Sku = "SKU-004",
                Nombre = "Cajas", UnidadMedidaId = UnidadCajaId, Activo = true,
            },
            new Producto
            {
                Id = ProductoInactivoId, EmpresaId = EmpresaAId, Sku = "SKU-003",
                Nombre = "Inactivo", UnidadMedidaId = UnidadUnId, Activo = false,
            },
            new Producto
            {
                Id = ProductoBId, EmpresaId = EmpresaBId, Sku = "SKU-B",
                Nombre = "Ajeno", UnidadMedidaId = UnidadUnId, Activo = true,
            });
        await db.SaveChangesAsync();

        return (db, new PedidosService(db));
    }

    private static CrearPedidoRequest PedidoValido(
        Guid? clienteId = null, Guid? almacenId = null,
        params CrearPedidoLineaRequest[] lineas) =>
        new(
            clienteId ?? ClienteAId,
            almacenId ?? AlmacenAId,
            " Jr. Entrega 123 ",
            null,
            null,
            " Nota de prueba ",
            lineas.Length > 0
                ? lineas
                : [new CrearPedidoLineaRequest(Producto1Id, 2)]);

    [Fact]
    public async Task Transicionar_ValidadoPorSupervisorYEnPreparacionPorOperario_CreaEventoEnLaMismaOperacion()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");

        // CA-01: Validado → En preparación por Operario/Supervisor.
        var dto = await service.TransicionarEstadoAsync(
            pedido.Id,
            new TransaccionPedidoRequest(EstadosPedido.Validado, null, null),
            EmpresaAId, UsuarioId, "Supervisor");
        Assert.Equal(EstadosPedido.Validado, dto.Estado);

        var eventos = await db.Set<EventoTrazabilidad>().ToListAsync();
        Assert.Equal(2, eventos.Count);
        var evento = eventos[1];
        Assert.Equal(EstadosPedido.Registrado, evento.EstadoAnterior);
        Assert.Equal(EstadosPedido.Validado, evento.EstadoNuevo);
        Assert.Equal(UsuarioId, evento.UsuarioId);
        Assert.Equal("Supervisor", evento.ActorRol);

        var dto2 = await service.TransicionarEstadoAsync(
            pedido.Id,
            new TransaccionPedidoRequest(EstadosPedido.EnPreparacion, null, null),
            EmpresaAId, UsuarioId, "Operario");
        Assert.Equal(EstadosPedido.EnPreparacion, dto2.Estado);

        var eventos2 = await db.Set<EventoTrazabilidad>().ToListAsync();
        Assert.Equal(3, eventos2.Count);
        var ultimo = eventos2[2];
        Assert.Equal(EstadosPedido.Validado, ultimo.EstadoAnterior);
        Assert.Equal(EstadosPedido.EnPreparacion, ultimo.EstadoNuevo);
        Assert.Equal(UsuarioId, ultimo.UsuarioId);
        Assert.Equal("Operario", ultimo.ActorRol);
    }

    [Fact]
    public async Task Transicionar_SaltoDirecto_409_NoCambiaPedidoNiCreaEvento()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");

        // CA-02: Registrado → Preparado no existe en el mapa.
        var error = await Assert.ThrowsAsync<PedidosException>(() =>
            service.TransicionarEstadoAsync(
                pedido.Id,
                new TransaccionPedidoRequest(EstadosPedido.Preparado, null, null),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(409, error.HttpStatus);
        Assert.Equal("PEDIDO_TRANSICION_INVALIDA", error.Code);

        // El pedido no cambia ni se crea evento.
        var entidad = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        Assert.Equal(EstadosPedido.Registrado, entidad.Estado);
        var eventos = await db.Set<EventoTrazabilidad>().ToListAsync();
        Assert.Single(eventos);
    }

    [Fact]
    public async Task Transicionar_EnRutaCanceladoPorSupervisor_409()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");

        // Poner el pedido en «En ruta» directamente en la BD de prueba.
        var entidad = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        entidad.Estado = EstadosPedido.EnRuta;
        await db.SaveChangesAsync();

        // CA-03: cancelar solo hasta «Preparado».
        var error = await Assert.ThrowsAsync<PedidosException>(() =>
            service.TransicionarEstadoAsync(
                pedido.Id,
                new TransaccionPedidoRequest(EstadosPedido.Cancelado, null, "Motivo"),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(409, error.HttpStatus);
        Assert.Equal("PEDIDO_TRANSICION_INVALIDA", error.Code);

        var actualizado = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        Assert.Equal(EstadosPedido.EnRuta, actualizado.Estado);
        Assert.Single(await db.Set<EventoTrazabilidad>().ToListAsync());
    }

    [Fact]
    public async Task Transicionar_PreparadoCanceladoConMotivo_ActualizaEstadoEventoYMotivo()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");

        var entidad = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        entidad.Estado = EstadosPedido.Preparado;
        await db.SaveChangesAsync();

        // CA-04: cancelar de «Preparado» con motivo.
        var dto = await service.TransicionarEstadoAsync(
            pedido.Id,
            new TransaccionPedidoRequest(EstadosPedido.Cancelado, null, "Cliente no disponible"),
            EmpresaAId, UsuarioId, "Supervisor");
        Assert.Equal(EstadosPedido.Cancelado, dto.Estado);
        Assert.Equal("Cliente no disponible", dto.MotivoCancelacion);

        var actualizado = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        Assert.Equal("Cliente no disponible", actualizado.MotivoCancelacion);

        var eventos = await db.Set<EventoTrazabilidad>().ToListAsync();
        var ultimo = eventos.Last();
        Assert.Equal(EstadosPedido.Preparado, ultimo.EstadoAnterior);
        Assert.Equal(EstadosPedido.Cancelado, ultimo.EstadoNuevo);
        Assert.Equal("Cliente no disponible", ultimo.Nota);
        Assert.Equal(UsuarioId, ultimo.UsuarioId);
        Assert.Equal("Supervisor", ultimo.ActorRol);

        // Cancelado sin motivo → 400.
        var entidadPreparado = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        entidadPreparado.Estado = EstadosPedido.Preparado;
        await db.SaveChangesAsync();
        var sinMotivo = await Assert.ThrowsAsync<PedidosException>(() =>
            service.TransicionarEstadoAsync(
                pedido.Id,
                new TransaccionPedidoRequest(EstadosPedido.Cancelado, null, null),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, sinMotivo.HttpStatus);
        Assert.Equal("PEDIDOS_DATOS_INVALIDOS", sinMotivo.Code);
    }

    [Fact]
    public async Task Transicionar_OperarioIntentaValidar_403()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");

        // CA-07: validar es Supervisor/Administrador.
        var error = await Assert.ThrowsAsync<AuthException>(() =>
            service.TransicionarEstadoAsync(
                pedido.Id,
                new TransaccionPedidoRequest(EstadosPedido.Validado, null, null),
                EmpresaAId, UsuarioId, "Operario"));
        Assert.Equal("SIN_PERMISO", error.Code);
        Assert.Equal(403, error.HttpStatus);

        // El pedido no cambia ni se crea evento.
        var entidad = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        Assert.Equal(EstadosPedido.Registrado, entidad.Estado);
        Assert.Single(await db.Set<EventoTrazabilidad>().ToListAsync());
    }

    [Fact]
    public async Task ObtenerEventos_OrdenadosYPaginados()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");

        await service.TransicionarEstadoAsync(
            pedido.Id,
            new TransaccionPedidoRequest(EstadosPedido.Validado, null, null),
            EmpresaAId, UsuarioId, "Supervisor");

        // CA-05: línea de tiempo ordenada por fecha.
        var eventos = await service.ObtenerEventosAsync(pedido.Id, EmpresaAId, 1, 20);
        Assert.Equal(2, eventos.Total);
        Assert.Equal(2, eventos.Items.Count);
        Assert.Null(eventos.Items[0].EstadoAnterior);
        Assert.Equal(EstadosPedido.Registrado, eventos.Items[0].EstadoNuevo);
        Assert.Equal(EstadosPedido.Validado, eventos.Items[1].EstadoNuevo);

        // Paginación con pageSize 1.
        var pagina = await service.ObtenerEventosAsync(pedido.Id, EmpresaAId, 1, 1);
        Assert.Single(pagina.Items);
        Assert.Equal(2, pagina.Total);

        // Pedido inexistente → 404.
        var error = await Assert.ThrowsAsync<PedidosException>(() =>
            service.ObtenerEventosAsync(Guid.NewGuid(), EmpresaAId, 1, 20));
        Assert.Equal(404, error.HttpStatus);
    }
}
