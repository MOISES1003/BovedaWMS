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

public class PedidosServiceTests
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
            .UseInMemoryDatabase($"boveda-pedidos-tests-{Guid.NewGuid()}")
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
                CantidadMinimaSugerida = 1m, IncrementoSugerido = 1m,
            },
            new UnidadMedida
            {
                Id = UnidadCajaId, Codigo = "CAJA", Nombre = "Caja",
                Descripcion = "Bulto", AdmiteDecimales = false, DecimalesSugeridos = 0,
                CantidadMinimaSugerida = 1m, IncrementoSugerido = 2m,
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
                Decimales = 0, CantidadMinima = 1m, Incremento = 1m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaAId, UnidadMedidaId = UnidadCajaId,
                Decimales = 0, CantidadMinima = 1m, Incremento = 2m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadKgId,
                Decimales = 1, CantidadMinima = 0.5m, Incremento = 0.5m, Activo = true,
            },
            new EmpresaUnidadMedida
            {
                EmpresaId = EmpresaBId, UnidadMedidaId = UnidadUnId,
                Decimales = 0, CantidadMinima = 1m, Incremento = 1m, Activo = true,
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
    public async Task CrearPedido_GeneraNumeroAgrupaLineasYRegistraEventoInicial()
    {
        var (db, service) = await CrearServicioAsync();
        var anio = DateTime.UtcNow.Year;

        // CA-01 + líneas repetidas: se agrupan sumando cantidades.
        var primero = await service.CrearPedidoAsync(
            PedidoValido(lineas:
            [
                new CrearPedidoLineaRequest(Producto1Id, 2),
                new CrearPedidoLineaRequest(Producto2Id, 1),
                new CrearPedidoLineaRequest(Producto1Id, 3.5m),
            ]),
            EmpresaAId, UsuarioId, "Supervisor");

        Assert.Equal($"PED-{anio}-0001", primero.Numero);
        Assert.Equal(EstadosPedido.Registrado, primero.Estado);
        Assert.Equal("Jr. Entrega 123", primero.DireccionEntrega);
        Assert.Equal("Nota de prueba", primero.Notas);
        Assert.Equal(2, primero.Lineas.Count);
        Assert.Equal(5.5m, primero.Lineas.Single(l => l.ProductoId == Producto1Id).Cantidad);

        var evento = Assert.Single(await db.Set<EventoTrazabilidad>().ToListAsync());
        Assert.Equal(primero.Id, evento.PedidoId);
        Assert.Null(evento.EstadoAnterior);
        Assert.Equal(EstadosPedido.Registrado, evento.EstadoNuevo);
        Assert.Equal(UsuarioId, evento.UsuarioId);
        Assert.Equal("Supervisor", evento.ActorRol);

        var segundo = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Administrador");
        Assert.Equal($"PED-{anio}-0002", segundo.Numero);

        // Otra empresa tiene su propia secuencia.
        var clienteB = new Cliente
        {
            EmpresaId = EmpresaBId, Tipo = "persona", Nombre = "Cliente B",
        };
        db.Set<Cliente>().Add(clienteB);
        await db.SaveChangesAsync();
        var otro = await service.CrearPedidoAsync(
            PedidoValido(clienteB.Id, AlmacenBId, new CrearPedidoLineaRequest(ProductoBId, 1)),
            EmpresaBId, UsuarioId, "Supervisor");
        Assert.Equal($"PED-{anio}-0001", otro.Numero);
    }

    [Fact]
    public async Task CrearPedido_SinLineasOCantidadCero_Es400()
    {
        var (db, service) = await CrearServicioAsync();

        // CA-02: sin líneas → 400 sin persistir nada.
        var sinLineas = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                new CrearPedidoRequest(
                    ClienteAId, AlmacenAId, "Jr. Entrega 123", null, null, null, []),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, sinLineas.HttpStatus);
        Assert.Equal("PEDIDOS_DATOS_INVALIDOS", sinLineas.Code);

        var cantidadCero = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                PedidoValido(lineas: [new CrearPedidoLineaRequest(Producto1Id, 0)]),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, cantidadCero.HttpStatus);

        Assert.Empty(db.Set<Pedido>());
        Assert.Empty(db.Set<PedidoLinea>());
        Assert.Empty(db.Set<EventoTrazabilidad>());
    }

    [Fact]
    public async Task CrearPedido_ValidaAlmacenClienteYProductos()
    {
        var (db, service) = await CrearServicioAsync();

        // CA-04: almacén de otra empresa → 404 sin revelar existencia.
        var ajeno = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                PedidoValido(almacenId: AlmacenBId), EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(404, ajeno.HttpStatus);

        // Almacén inactivo → 400.
        var almacen = await db.Set<AlmacenEntidad>().FirstAsync(a => a.Id == AlmacenAId);
        almacen.Activo = false;
        await db.SaveChangesAsync();
        var inactivo = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(PedidoValido(), EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, inactivo.HttpStatus);
        almacen.Activo = true;
        await db.SaveChangesAsync();

        // Producto inactivo → 400; producto de otra empresa → 404.
        var prodInactivo = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                PedidoValido(lineas: [new CrearPedidoLineaRequest(ProductoInactivoId, 1)]),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, prodInactivo.HttpStatus);

        var prodAjeno = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                PedidoValido(lineas: [new CrearPedidoLineaRequest(ProductoBId, 1)]),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(404, prodAjeno.HttpStatus);

        // Cliente de otra empresa o inexistente → 404.
        var clienteAjeno = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                PedidoValido(clienteId: Guid.NewGuid()), EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(404, clienteAjeno.HttpStatus);

        // CA-07: ventana invertida (solo fecha) → 400.
        var ventana = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                new CrearPedidoRequest(
                    ClienteAId, AlmacenAId, "Jr. Entrega 123",
                    new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 23), null,
                    [new CrearPedidoLineaRequest(Producto1Id, 1)]),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, ventana.HttpStatus);
        Assert.Equal("PEDIDOS_DATOS_INVALIDOS", ventana.Code);

        Assert.Empty(db.Set<Pedido>());
    }

    [Fact]
    public async Task CrearPedido_ValidaR04ContraLaUnidadDelProducto_YFechasSinHora()
    {
        var (db, service) = await CrearServicioAsync();

        // CA-08: mínimo, decimales e incremento de la unidad configurada.
        async Task Invalidar(decimal cantidad)
        {
            var ex = await Assert.ThrowsAsync<PedidosException>(() =>
                service.CrearPedidoAsync(
                    PedidoValido(lineas: [new CrearPedidoLineaRequest(Producto1Id, cantidad)]),
                    EmpresaAId, UsuarioId, "Supervisor"));
            Assert.Equal(400, ex.HttpStatus);
            Assert.Equal("PEDIDOS_DATOS_INVALIDOS", ex.Code);
        }

        await Invalidar(0.25m); // menor que el mínimo 0.5
        await Invalidar(1.25m); // más de 1 decimal permitido
        await Invalidar(1.3m);  // fuera de incremento (0.5 desde 0.5)

        // Líneas repetidas: cada una válida, pero el total agrupado no cumple
        // (CAJA: mínimo 1, incremento 2 → 1 + 1 = 2 no es válido).
        var agrupado = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearPedidoAsync(
                PedidoValido(lineas:
                [
                    new CrearPedidoLineaRequest(Producto3Id, 1),
                    new CrearPedidoLineaRequest(Producto3Id, 1),
                ]),
                EmpresaAId, UsuarioId, "Supervisor"));
        Assert.Equal(400, agrupado.HttpStatus);
        Assert.Contains("total agrupado", agrupado.Message);

        Assert.Empty(db.Set<Pedido>());

        // Valor válido + ventana de entrega sin hora se guarda y devuelve tal cual.
        var pedido = await service.CrearPedidoAsync(
            new CrearPedidoRequest(
                ClienteAId, AlmacenAId, "Jr. Entrega 123",
                new DateOnly(2026, 12, 24), new DateOnly(2026, 12, 26), null,
                [new CrearPedidoLineaRequest(Producto1Id, 1.5m)]),
            EmpresaAId, UsuarioId, "Supervisor");

        Assert.Equal(new DateOnly(2026, 12, 24), pedido.VentanaEntregaInicio);
        Assert.Equal(new DateOnly(2026, 12, 26), pedido.VentanaEntregaFin);
        var linea = Assert.Single(pedido.Lineas);
        Assert.Equal(UnidadKgId, linea.UnidadMedidaId);
        Assert.Equal("KG", linea.UnidadMedida);
        Assert.Equal("Kilogramo", linea.UnidadMedidaNombre);
        Assert.Equal(1, linea.Decimales);
        Assert.Equal(0.5m, linea.CantidadMinima);
        Assert.Equal(0.5m, linea.Incremento);
        Assert.Equal(1.5m, linea.Cantidad);
    }

    [Fact]
    public async Task EditarPedido_SoloEnRegistrado_YReemplazaLineas()
    {
        var (db, service) = await CrearServicioAsync();
        var pedido = await service.CrearPedidoAsync(
            PedidoValido(lineas: [new CrearPedidoLineaRequest(Producto1Id, 2)]),
            EmpresaAId, UsuarioId, "Supervisor");

        // Editar en Registrado reemplaza líneas y conserva número/evento.
        var editado = await service.EditarPedidoAsync(
            pedido.Id,
            new EditarPedidoRequest(
                ClienteAId, AlmacenAId, "Nueva dirección", null, null, null,
                [new CrearPedidoLineaRequest(Producto2Id, 4)]),
            EmpresaAId);
        Assert.Equal(pedido.Numero, editado.Numero);
        Assert.Equal("Nueva dirección", editado.DireccionEntrega);
        var linea = Assert.Single(editado.Lineas);
        Assert.Equal(Producto2Id, linea.ProductoId);
        Assert.Equal(4, linea.Cantidad);
        Assert.Single(await db.Set<EventoTrazabilidad>().ToListAsync());

        // CA-05: en Validado ya no se puede editar → 409.
        var entidad = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        entidad.Estado = EstadosPedido.Validado;
        await db.SaveChangesAsync();

        var error = await Assert.ThrowsAsync<PedidosException>(() =>
            service.EditarPedidoAsync(
                pedido.Id,
                new EditarPedidoRequest(
                    ClienteAId, AlmacenAId, "Otra", null, null, null,
                    [new CrearPedidoLineaRequest(Producto1Id, 1)]),
                EmpresaAId));
        Assert.Equal(409, error.HttpStatus);
        Assert.Equal("PEDIDO_NO_EDITABLE", error.Code);

        // Pedido de otra empresa → 404.
        var ajeno = await Assert.ThrowsAsync<PedidosException>(() =>
            service.EditarPedidoAsync(
                pedido.Id,
                new EditarPedidoRequest(
                    ClienteAId, AlmacenAId, "Otra", null, null, null,
                    [new CrearPedidoLineaRequest(Producto1Id, 1)]),
                EmpresaBId));
        Assert.Equal(404, ajeno.HttpStatus);
    }

    [Fact]
    public async Task ListarPedidos_FiltraPorEstadoAlmacenClienteYBusqueda()
    {
        var (_, service) = await CrearServicioAsync();
        var primero = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");
        var segundo = await service.CrearPedidoAsync(
            PedidoValido(almacenId: AlmacenAId, clienteId: ClienteAId,
                lineas: [new CrearPedidoLineaRequest(Producto2Id, 1)]),
            EmpresaAId, UsuarioId, "Supervisor");

        var porNumero = await service.ListarPedidosAsync(
            EmpresaAId, null, null, null, segundo.Numero, 1, 20);
        Assert.Equal(segundo.Id, Assert.Single(porNumero.Items).Id);

        var porCliente = await service.ListarPedidosAsync(
            EmpresaAId, null, AlmacenAId, ClienteAId, "Cliente A", 1, 20);
        Assert.Equal(2, porCliente.Total);

        var porEstado = await service.ListarPedidosAsync(
            EmpresaAId, EstadosPedido.Validado, null, null, null, 1, 20);
        Assert.Empty(porEstado.Items);

        var otraEmpresa = await service.ListarPedidosAsync(
            EmpresaBId, null, null, null, null, 1, 20);
        Assert.Empty(otraEmpresa.Items);

        var detalle = await service.ObtenerPedidoAsync(primero.Id, EmpresaAId);
        Assert.Equal(primero.Numero, detalle.Numero);
    }

    [Fact]
    public async Task Clientes_AltaListadoYEdicion_ConValidaciones()
    {
        var (db, service) = await CrearServicioAsync();

        var creado = await service.CrearClienteAsync(
            new CrearClienteRequest(" Empresa ", "  Nuevo Cliente  ", " c@x.com ", null, null),
            EmpresaAId);
        Assert.Equal("empresa", creado.Tipo);
        Assert.Equal("Nuevo Cliente", creado.Nombre);
        Assert.Equal("c@x.com", creado.Email);

        // Tipo inválido o nombre vacío → 400.
        var tipo = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearClienteAsync(
                new CrearClienteRequest("otro", "X", null, null, null), EmpresaAId));
        Assert.Equal(400, tipo.HttpStatus);
        var nombre = await Assert.ThrowsAsync<PedidosException>(() =>
            service.CrearClienteAsync(
                new CrearClienteRequest("persona", "  ", null, null, null), EmpresaAId));
        Assert.Equal(400, nombre.HttpStatus);

        var listado = await service.ListarClientesAsync(EmpresaAId, "nuevo", 1, 20);
        Assert.Equal(creado.Id, Assert.Single(listado.Items).Id);
        Assert.Empty((await service.ListarClientesAsync(EmpresaBId, null, 1, 20)).Items);

        var editado = await service.EditarClienteAsync(
            creado.Id,
            new EditarClienteRequest("persona", "Cliente Editado", null, "999", "Dir"),
            EmpresaAId);
        Assert.Equal("persona", editado.Tipo);
        Assert.Equal("Cliente Editado", editado.Nombre);
        Assert.Equal("Dir", editado.Direccion);

        var ajeno = await Assert.ThrowsAsync<PedidosException>(() =>
            service.EditarClienteAsync(
                creado.Id, new EditarClienteRequest("persona", "X", null, null, null),
                EmpresaBId));
        Assert.Equal(404, ajeno.HttpStatus);
        Assert.NotNull(db);
    }

    [Fact]
    public async Task ReferenciasAlmacen_DetectaPedidosAbiertos()
    {
        var (db, service) = await CrearServicioAsync();
        var referencias = new ReferenciasAlmacen(db);

        var pedido = await service.CrearPedidoAsync(
            PedidoValido(), EmpresaAId, UsuarioId, "Supervisor");
        Assert.True(await referencias.TienePedidosAbiertosAsync(AlmacenAId));

        var entidad = await db.Set<Pedido>().FirstAsync(p => p.Id == pedido.Id);
        entidad.Estado = EstadosPedido.Entregado;
        await db.SaveChangesAsync();
        Assert.False(await referencias.TienePedidosAbiertosAsync(AlmacenAId));
    }
}
