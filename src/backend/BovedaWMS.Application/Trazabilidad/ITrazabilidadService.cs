using BovedaWMS.Application.Common;

namespace BovedaWMS.Application.Trazabilidad;

/// <summary>Incidencias de pedidos (spec-005, CA-06).</summary>
public interface ITrazabilidadService
{
    Task<IncidenciaDto> CrearIncidenciaAsync(
        Guid pedidoId, CrearIncidenciaRequest request, Guid empresaId,
        Guid usuarioId, string actorRol,
        CancellationToken ct = default);

    Task<IncidenciaDto> ResolverIncidenciaAsync(
        Guid incidenciaId, ResolverIncidenciaRequest request, Guid empresaId,
        Guid usuarioId, string actorRol,
        CancellationToken ct = default);

    Task<IncidenciaDto> CerrarIncidenciaAsync(
        Guid incidenciaId, Guid empresaId, Guid usuarioId, string actorRol,
        CancellationToken ct = default);

    Task<PagedResult<IncidenciaDto>> ListarIncidenciasAsync(
        Guid pedidoId, Guid empresaId, int page, int pageSize,
        CancellationToken ct = default);
}
