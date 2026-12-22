namespace BovedaWMS.Application.Pedidos;

public record ClienteDto(
    Guid Id,
    Guid EmpresaId,
    string Tipo,
    string Nombre,
    string? Email,
    string? Telefono,
    string? Direccion,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record CrearClienteRequest(
    string? Tipo,
    string? Nombre,
    string? Email,
    string? Telefono,
    string? Direccion);

public record EditarClienteRequest(
    string? Tipo,
    string? Nombre,
    string? Email,
    string? Telefono,
    string? Direccion);

/// <summary>Línea con la unidad y la configuración vigente de la empresa (enmienda spec-004 2026-12-22).</summary>
public record PedidoLineaDto(
    Guid Id,
    Guid ProductoId,
    string ProductoSku,
    string ProductoNombre,
    Guid UnidadMedidaId,
    string UnidadMedida,
    string UnidadMedidaNombre,
    int Decimales,
    decimal CantidadMinima,
    decimal Incremento,
    decimal Cantidad);

public record PedidoResumenDto(
    Guid Id,
    string Numero,
    string Estado,
    Guid ClienteId,
    string ClienteNombre,
    Guid AlmacenId,
    string AlmacenCodigo,
    string AlmacenNombre,
    string DireccionEntrega,
    int CantidadLineas,
    DateTime CreadoEn,
    DateTime ActualizadoEn);

public record PedidoDto(
    Guid Id,
    Guid EmpresaId,
    string Numero,
    string Estado,
    Guid ClienteId,
    string ClienteNombre,
    Guid AlmacenId,
    string AlmacenCodigo,
    string AlmacenNombre,
    string DireccionEntrega,
    DateOnly? VentanaEntregaInicio,
    DateOnly? VentanaEntregaFin,
    string? Notas,
    string? MotivoCancelacion,
    Guid CreadoPorId,
    DateTime CreadoEn,
    DateTime ActualizadoEn,
    IReadOnlyList<PedidoLineaDto> Lineas);

public record CrearPedidoLineaRequest(Guid ProductoId, decimal Cantidad);

public record CrearPedidoRequest(
    Guid ClienteId,
    Guid AlmacenId,
    string? DireccionEntrega,
    DateOnly? VentanaEntregaInicio,
    DateOnly? VentanaEntregaFin,
    string? Notas,
    IReadOnlyList<CrearPedidoLineaRequest>? Lineas);

public record EditarPedidoRequest(
    Guid ClienteId,
    Guid AlmacenId,
    string? DireccionEntrega,
    DateOnly? VentanaEntregaInicio,
    DateOnly? VentanaEntregaFin,
    string? Notas,
    IReadOnlyList<CrearPedidoLineaRequest>? Lineas);

/// <summary>Transición de estado solicitada (spec-005): destino, nota opcional
/// y motivo obligatorio para «Cancelado».</summary>
public record TransaccionPedidoRequest(
    string EstadoNuevo,
    string? Nota,
    string? Motivo);

/// <summary>Evento de trazabilidad de un pedido (R-01).</summary>
public record EventoDto(
    Guid Id,
    Guid PedidoId,
    string? EstadoAnterior,
    string EstadoNuevo,
    Guid UsuarioId,
    string ActorRol,
    string? Nota,
    DateTime CreadoEn);
