using BovedaWMS.Domain.Comun;
using BovedaWMS.Domain.Identidad;

namespace BovedaWMS.Domain.Pedidos;

/// <summary>
/// Estados del pedido (docs/business/ciclo-de-vida-y-reglas.md). En spec-004
/// el pedido nace en <see cref="Registrado"/>; las transiciones las valida
/// spec-005 sobre estos mismos valores.
/// </summary>
public static class EstadosPedido
{
    public const string Registrado = "Registrado";
    public const string Validado = "Validado";
    public const string EnPreparacion = "En preparación";
    public const string Preparado = "Preparado";
    public const string AsignadoATransportista = "Asignado a transportista";
    public const string Recogido = "Recogido";
    public const string EnRuta = "En ruta";
    public const string Entregado = "Entregado";
    public const string Cancelado = "Cancelado";
    public const string Devuelto = "Devuelto";

    public static readonly IReadOnlyList<string> Todos =
    [
        Registrado, Validado, EnPreparacion, Preparado, AsignadoATransportista,
        Recogido, EnRuta, Entregado, Cancelado, Devuelto,
    ];
}

/// <summary>
/// Pedido manual de una empresa (spec-004). Nace en <c>Registrado</c>, con
/// un almacén de origen y líneas de productos activos; solo se edita
/// mientras está en <c>Registrado</c>. Nunca se borra (R-09).
/// </summary>
public class Pedido
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    public Guid AlmacenId { get; set; }
    public Domain.Almacen.Almacen Almacen { get; set; } = null!;
    public Guid ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    /// <summary>Número visible único por empresa: `PED-AAAA-NNNN`, generado en servidor.</summary>
    public required string Numero { get; set; }
    public required string Estado { get; set; }
    public required string DireccionEntrega { get; set; }
    public DateOnly? VentanaEntregaInicio { get; set; }
    public DateOnly? VentanaEntregaFin { get; set; }
    public string? Notas { get; set; }
    public string? MotivoCancelacion { get; set; }
    public Guid CreadoPorId { get; set; }
    public UsuarioApp CreadoPor { get; set; } = null!;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<PedidoLinea> Lineas { get; set; } = [];
}

/// <summary>Línea de pedido: producto activo y cantidad mayor que cero (R-04).</summary>
public class PedidoLinea
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid PedidoId { get; set; }
    public Pedido Pedido { get; set; } = null!;
    public Guid ProductoId { get; set; }
    public Domain.Catalogo.Producto Producto { get; set; } = null!;
    public decimal Cantidad { get; set; }
}
