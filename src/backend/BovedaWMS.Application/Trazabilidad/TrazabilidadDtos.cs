namespace BovedaWMS.Application.Trazabilidad;

/// <summary>Datos para registrar una incidencia de un pedido (spec-005, CA-06).</summary>
public record CrearIncidenciaRequest(
    string Tipo,
    string Descripcion);

/// <summary>Datos para resolver una incidencia (spec-005, CA-06).</summary>
public record ResolverIncidenciaRequest(
    string Resolucion);

/// <summary>Incidencia con su estado y actores de resolución/cierre (CA-06).</summary>
public record IncidenciaDto(
    Guid Id,
    Guid PedidoId,
    string Tipo,
    string Descripcion,
    string Estado,
    string? Resolucion,
    Guid CreadaPorId,
    DateTime CreadoEn,
    Guid? ResueltoPorId,
    DateTime? ResueltoEn,
    Guid? CerradoPorId,
    DateTime? CerradoEn);
