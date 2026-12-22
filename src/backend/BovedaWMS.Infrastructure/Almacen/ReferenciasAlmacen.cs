using BovedaWMS.Application.Almacen;
using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Almacen;

/// <summary>
/// Referencias vivas de Pedidos sobre un almacén (spec-004): un almacén con
/// pedidos abiertos no puede desactivarse (spec-002, CA-03).
/// </summary>
public class ReferenciasAlmacen(BovedaWMSDbContext db) : IReferenciasAlmacen
{
    public Task<bool> TienePedidosAbiertosAsync(Guid almacenId, CancellationToken ct = default) =>
        db.Set<Pedido>().AnyAsync(p =>
            p.AlmacenId == almacenId &&
            p.Estado != EstadosPedido.Entregado &&
            p.Estado != EstadosPedido.Cancelado &&
            p.Estado != EstadosPedido.Devuelto, ct);
}
