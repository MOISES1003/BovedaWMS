using BovedaWMS.Application.Almacen;

namespace BovedaWMS.Infrastructure.Almacen;

/// <summary>
/// Sin referencias vivas todavía: Pedidos (spec-004) e Inventario (spec-006)
/// aún no existen. Cuando lleguen, esta implementación consultará sus datos
/// a través de sus servicios (modulos.md, regla 1) sin tocar este módulo.
/// </summary>
public class ReferenciasAlmacen : IReferenciasAlmacen
{
    public Task<bool> TienePedidosAbiertosAsync(Guid almacenId, CancellationToken ct = default) =>
        Task.FromResult(false);
}
