using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Trazabilidad;
using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Domain.Trazabilidad;
using BovedaWMS.Infrastructure.Persistencia;
using BovedaWMS.Infrastructure.Trazabilidad;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Tests;

/// <summary>Incidencias (spec-005, CA-06): alta por Operario, resolución y
/// cierre por Supervisor/Administrador.</summary>
public class TrazabilidadServiceTests
{
    private static readonly Guid EmpresaId = Guid.NewGuid();
    private static readonly Guid UsuarioId = Guid.NewGuid();

    private static async Task<(BovedaWMSDbContext Db, TrazabilidadService Service, Guid PedidoId)>
        CrearAsync()
    {
        var options = new DbContextOptionsBuilder<BovedaWMSDbContext>()
            .UseInMemoryDatabase($"boveda-trazabilidad-tests-{Guid.NewGuid()}")
            .Options;
        var db = new BovedaWMSDbContext(options);
        await db.Database.EnsureCreatedAsync();

        // Pedido mínimo (las FKs no se validan con el proveedor InMemory).
        var pedido = new Pedido
        {
            Id = Guid.NewGuid(),
            EmpresaId = EmpresaId,
            AlmacenId = Guid.NewGuid(),
            ClienteId = Guid.NewGuid(),
            Numero = "PED-2026-0001",
            Estado = EstadosPedido.Registrado,
            DireccionEntrega = "Av. Test 1",
            CreadoPorId = UsuarioId,
        };
        db.Set<Pedido>().Add(pedido);
        await db.SaveChangesAsync();

        return (db, new TrazabilidadService(db), pedido.Id);
    }

    private static async Task<IncidenciaDto> CrearIncidenciaAsync(
        TrazabilidadService service, Guid pedidoId,
        string tipo = "Producto faltante", string descripcion = "El producto no llegó")
    {
        var incidencia = await service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest(tipo, descripcion),
            EmpresaId, UsuarioId, "Operario");
        return incidencia;
    }

    [Fact]
    public async Task CrearIncidencia_Operario_CreaIncidenciaAbierta()
    {
        var (db, service, pedidoId) = await CrearAsync();

        // CA-06: el alta la registra un Operario.
        var incidencia = await service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest("Producto faltante", "El producto no llegó"),
            EmpresaId, UsuarioId, "Operario");
        Assert.Equal("abierta", incidencia.Estado);
        Assert.Equal(pedidoId, incidencia.PedidoId);
        Assert.Equal(UsuarioId, incidencia.CreadaPorId);
        Assert.Null(incidencia.Resolucion);

        var persistida = await db.Set<Incidencia>().SingleAsync(i => i.PedidoId == pedidoId);
        Assert.Equal("abierta", persistida.Estado);

        // Otro rol → 403 SIN_PERMISO.
        var error = await Assert.ThrowsAsync<AuthException>(() => service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest("X", "Y"), EmpresaId, UsuarioId, "Supervisor"));
        Assert.Equal("SIN_PERMISO", error.Code);
        Assert.Equal(403, error.HttpStatus);
    }

    [Fact]
    public async Task CrearIncidencia_SinTipoONoDescripcionOExcesos_400()
    {
        var (_, service, pedidoId) = await CrearAsync();

        var sinTipo = await Assert.ThrowsAsync<TrazabilidadException>(() => service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest("", "Descripción"), EmpresaId, UsuarioId, "Operario"));
        Assert.Equal(400, sinTipo.HttpStatus);
        Assert.Equal("INCIDENCIA_DATAS_INVALIDOS", sinTipo.Code);

        var sinDescripcion = await Assert.ThrowsAsync<TrazabilidadException>(() => service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest("Tipo", "  "), EmpresaId, UsuarioId, "Operario"));
        Assert.Equal(400, sinDescripcion.HttpStatus);
        Assert.Equal("INCIDENCIA_DATAS_INVALIDOS", sinDescripcion.Code);

        var tipoLargo = await Assert.ThrowsAsync<TrazabilidadException>(() => service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest(new string('a', 51), "Descripción"), EmpresaId, UsuarioId, "Operario"));
        Assert.Equal(400, tipoLargo.HttpStatus);

        var descripcionLarga = await Assert.ThrowsAsync<TrazabilidadException>(() => service.CrearIncidenciaAsync(
            pedidoId, new CrearIncidenciaRequest("Tipo", new string('a', 1001)), EmpresaId, UsuarioId, "Operario"));
        Assert.Equal(400, descripcionLarga.HttpStatus);
    }

    [Fact]
    public async Task ResolverIncidencia_PorSupervisor_ActualizaEstadoResuelta()
    {
        var (db, service, pedidoId) = await CrearAsync();
        var incidencia = await CrearIncidenciaAsync(service, pedidoId);

        // CA-06: resolver con resolución por Supervisor.
        var resuelta = await service.ResolverIncidenciaAsync(
            incidencia.Id, new ResolverIncidenciaRequest("Resuelto: faltó el producto"),
            EmpresaId, UsuarioId, "Supervisor");
        Assert.Equal("resuelta", resuelta.Estado);
        Assert.Equal("Resuelto: faltó el producto", resuelta.Resolucion);
        Assert.Equal(UsuarioId, resuelta.ResueltoPorId);
        Assert.NotNull(resuelta.ResueltoEn);

        var persistida = await db.Set<Incidencia>().SingleAsync(i => i.Id == incidencia.Id);
        Assert.Equal("resuelta", persistida.Estado);
        Assert.Equal("Resuelto: faltó el producto", persistida.Resolucion);
        Assert.Equal(UsuarioId, persistida.ResueltoPorId);

        // Operario no puede resolver una incidencia abierta.
        var otra = await CrearIncidenciaAsync(service, pedidoId);
        var error = await Assert.ThrowsAsync<AuthException>(() => service.ResolverIncidenciaAsync(
            otra.Id, new ResolverIncidenciaRequest("otra"), EmpresaId, UsuarioId, "Operario"));
        Assert.Equal("SIN_PERMISO", error.Code);
        Assert.Equal(403, error.HttpStatus);
    }

    [Fact]
    public async Task ResolverIncidencia_SinResolucion_400()
    {
        var (_, service, pedidoId) = await CrearAsync();
        var incidencia = await CrearIncidenciaAsync(service, pedidoId);

        var ex = await Assert.ThrowsAsync<TrazabilidadException>(() => service.ResolverIncidenciaAsync(
            incidencia.Id, new ResolverIncidenciaRequest("  "), EmpresaId, UsuarioId, "Supervisor"));
        Assert.Equal(400, ex.HttpStatus);
        Assert.Equal("INCIDENCIA_DATAS_INVALIDOS", ex.Code);
    }

    [Fact]
    public async Task ResolverIncidencia_EstadoNoAbierta_409()
    {
        var (_, service, pedidoId) = await CrearAsync();
        var incidencia = await CrearIncidenciaAsync(service, pedidoId);

        await service.ResolverIncidenciaAsync(
            incidencia.Id, new ResolverIncidenciaRequest("Resuelto: faltó el producto"),
            EmpresaId, UsuarioId, "Supervisor");

        // Ya resuelta → resolver de nuevo → 409.
        var error = await Assert.ThrowsAsync<TrazabilidadException>(() => service.ResolverIncidenciaAsync(
            incidencia.Id, new ResolverIncidenciaRequest("Otra resolución"),
            EmpresaId, UsuarioId, "Supervisor"));
        Assert.Equal(409, error.HttpStatus);
        Assert.Equal("INCIDENCIA_ESTADO_INVALIDA", error.Code);
    }

    [Fact]
    public async Task CerrarIncidencia_PorAdministrador_Cierra()
    {
        var (db, service, pedidoId) = await CrearAsync();
        var incidencia = await CrearIncidenciaAsync(service, pedidoId);

        // CA-06: cerrar por Administrador.
        var cerrada = await service.CerrarIncidenciaAsync(
            incidencia.Id, EmpresaId, UsuarioId, "Administrador");
        Assert.Equal("cerrada", cerrada.Estado);
        Assert.Null(cerrada.Resolucion);
        Assert.Equal(UsuarioId, cerrada.CerradoPorId);
        Assert.NotNull(cerrada.CerradoEn);

        var persistida = await db.Set<Incidencia>().SingleAsync(i => i.Id == incidencia.Id);
        Assert.Equal("cerrada", persistida.Estado);
        Assert.Equal(UsuarioId, persistida.CerradoPorId);

        // Operario no puede cerrar una incidencia abierta.
        var otra = await CrearIncidenciaAsync(service, pedidoId);
        var error = await Assert.ThrowsAsync<AuthException>(() => service.CerrarIncidenciaAsync(
            otra.Id, EmpresaId, UsuarioId, "Operario"));
        Assert.Equal("SIN_PERMISO", error.Code);
        Assert.Equal(403, error.HttpStatus);
    }

    [Fact]
    public async Task CerrarIncidencia_EstadoNoAbierta_409()
    {
        var (_, service, pedidoId) = await CrearAsync();
        var incidencia = await CrearIncidenciaAsync(service, pedidoId);

        await service.ResolverIncidenciaAsync(
            incidencia.Id, new ResolverIncidenciaRequest("Resuelto: faltó el producto"),
            EmpresaId, UsuarioId, "Supervisor");

        // Ya resuelta → cerrar → 409.
        var error = await Assert.ThrowsAsync<TrazabilidadException>(() => service.CerrarIncidenciaAsync(
            incidencia.Id, EmpresaId, UsuarioId, "Supervisor"));
        Assert.Equal(409, error.HttpStatus);
        Assert.Equal("INCIDENCIA_ESTADO_INVALIDA", error.Code);
    }

    [Fact]
    public async Task ListarIncidencias_Paginado_YOrdenadoPorCreadoEn()
    {
        var (_, service, pedidoId) = await CrearAsync();
        await CrearIncidenciaAsync(service, pedidoId, "Primera", "Primera incidencia");
        await CrearIncidenciaAsync(service, pedidoId, "Segunda", "Segunda incidencia");

        var listado = await service.ListarIncidenciasAsync(pedidoId, EmpresaId, 1, 20);
        Assert.Equal(2, listado.Total);
        Assert.Equal(2, listado.Items.Count);
        Assert.Equal("Primera", listado.Items[0].Tipo);
        Assert.Equal("Segunda", listado.Items[1].Tipo);

        var pagina = await service.ListarIncidenciasAsync(pedidoId, EmpresaId, 1, 1);
        Assert.Single(pagina.Items);
        Assert.Equal(2, pagina.Total);

        // Pedido inexistente → 404.
        var error = await Assert.ThrowsAsync<TrazabilidadException>(() =>
            service.ListarIncidenciasAsync(Guid.NewGuid(), EmpresaId, 1, 20));
        Assert.Equal(404, error.HttpStatus);
    }

    [Fact]
    public async Task PedidoYIncidenciaInexistentes_404()
    {
        var (_, service, _) = await CrearAsync();

        var errorPedido = await Assert.ThrowsAsync<TrazabilidadException>(() => service.CrearIncidenciaAsync(
            Guid.NewGuid(), new CrearIncidenciaRequest("Tipo", "Descripción"),
            EmpresaId, UsuarioId, "Operario"));
        Assert.Equal(404, errorPedido.HttpStatus);
        Assert.Equal("INCIDENCIA_NO_ENCONTRADO", errorPedido.Code);

        var errorIncidencia = await Assert.ThrowsAsync<TrazabilidadException>(() => service.ResolverIncidenciaAsync(
            Guid.NewGuid(), new ResolverIncidenciaRequest("Resolución"),
            EmpresaId, UsuarioId, "Supervisor"));
        Assert.Equal(404, errorIncidencia.HttpStatus);
        Assert.Equal("INCIDENCIA_NO_ENCONTRADO", errorIncidencia.Code);
    }
}
