using BovedaWMS.Application.Common;

namespace BovedaWMS.Application.Almacen;

/// <summary>
/// Estructura física de la empresa del actor (spec-002, módulo Almacén).
/// Toda operación recibe el `empresaId` del token y se acota a él (R-12);
/// un id de otra empresa se comporta como no encontrado (404).
/// </summary>
public interface IAlmacenService
{
    Task<EmpresaDto> ObtenerEmpresaActualAsync(Guid empresaId, CancellationToken ct = default);
    Task<EstructuraDto> ObtenerEstructuraAsync(Guid empresaId, CancellationToken ct = default);

    Task<PagedResult<AlmacenDto>> ListarAlmacenesAsync(
        Guid empresaId, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<AlmacenDto> ObtenerAlmacenAsync(Guid almacenId, Guid empresaId, CancellationToken ct = default);
    Task<AlmacenDto> CrearAlmacenAsync(CrearAlmacenRequest request, Guid empresaId, CancellationToken ct = default);
    Task<AlmacenDto> EditarAlmacenAsync(Guid almacenId, EditarAlmacenRequest request, Guid empresaId, CancellationToken ct = default);

    Task<IReadOnlyList<ZonaDto>> ListarZonasAsync(Guid almacenId, Guid empresaId, CancellationToken ct = default);
    Task<ZonaDto> CrearZonaAsync(Guid almacenId, CrearZonaRequest request, Guid empresaId, CancellationToken ct = default);
    Task<ZonaDto> EditarZonaAsync(Guid zonaId, EditarZonaRequest request, Guid empresaId, CancellationToken ct = default);

    Task<IReadOnlyList<UbicacionDto>> ListarUbicacionesAsync(Guid zonaId, Guid empresaId, CancellationToken ct = default);
    Task<UbicacionDto> CrearUbicacionAsync(Guid zonaId, CrearUbicacionRequest request, Guid empresaId, CancellationToken ct = default);
    Task<UbicacionDto> EditarUbicacionAsync(Guid ubicacionId, EditarUbicacionRequest request, Guid empresaId, CancellationToken ct = default);
}

/// <summary>
/// Referencias vivas de otros módulos sobre un almacén. Regla de interacción
/// de módulos (modulos.md): Almacén no toca tablas ajenas; pregunta aquí.
/// Spec-004 conectará pedidos abiertos; spec-006, existencias/movimientos.
/// </summary>
public interface IReferenciasAlmacen
{
    Task<bool> TienePedidosAbiertosAsync(Guid almacenId, CancellationToken ct = default);
}
