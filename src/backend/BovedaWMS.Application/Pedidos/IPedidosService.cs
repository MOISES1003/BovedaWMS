using BovedaWMS.Application.Common;

namespace BovedaWMS.Application.Pedidos;

/// <summary>Clientes y pedidos manuales de la empresa del token (spec-004).</summary>
public interface IPedidosService
{
    Task<PagedResult<ClienteDto>> ListarClientesAsync(
        Guid empresaId, string? search, int page, int pageSize,
        CancellationToken ct = default);

    Task<ClienteDto> CrearClienteAsync(
        CrearClienteRequest request, Guid empresaId, CancellationToken ct = default);

    Task<ClienteDto> EditarClienteAsync(
        Guid clienteId, EditarClienteRequest request, Guid empresaId, CancellationToken ct = default);

    Task<PagedResult<PedidoResumenDto>> ListarPedidosAsync(
        Guid empresaId, string? estado, Guid? almacenId, Guid? clienteId, string? search,
        int page, int pageSize, CancellationToken ct = default);

    Task<PedidoDto> ObtenerPedidoAsync(
        Guid pedidoId, Guid empresaId, CancellationToken ct = default);

    Task<PedidoDto> CrearPedidoAsync(
        CrearPedidoRequest request, Guid empresaId, Guid usuarioId, string actorRol,
        CancellationToken ct = default);

    Task<PedidoDto> EditarPedidoAsync(
        Guid pedidoId, EditarPedidoRequest request, Guid empresaId,
        CancellationToken ct = default);

    Task<PedidoDto> TransicionarEstadoAsync(
        Guid pedidoId, TransaccionPedidoRequest request, Guid empresaId,
        Guid usuarioId, string actorRol,
        CancellationToken ct = default);

    Task<PagedResult<EventoDto>> ObtenerEventosAsync(
        Guid pedidoId, Guid empresaId, int page, int pageSize,
        CancellationToken ct = default);
}
