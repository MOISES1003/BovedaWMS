using BovedaWMS.Domain.Comun;
using BovedaWMS.Domain.Pedidos;

namespace BovedaWMS.Domain.Trazabilidad;

/// <summary>
/// Evento de trazabilidad de un pedido (R-01): append-only, sin
/// <c>ActualizadoEn</c>. En spec-004 solo se inserta el evento inicial al
/// crear el pedido; las transiciones llegan con spec-005.
/// </summary>
public class EventoTrazabilidad
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    public Guid PedidoId { get; set; }
    public Pedido Pedido { get; set; } = null!;
    public string? EstadoAnterior { get; set; }
    public required string EstadoNuevo { get; set; }
    public Guid UsuarioId { get; set; }
    public Domain.Identidad.UsuarioApp Usuario { get; set; } = null!;
    public required string ActorRol { get; set; }
    public string? Nota { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
