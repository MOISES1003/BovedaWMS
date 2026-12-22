using BovedaWMS.Domain.Comun;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Domain.Pedidos;

namespace BovedaWMS.Domain.Trazabilidad;

/// <summary>Estados de una incidencia (CA-06).</summary>
public static class EstadosIncidencia
{
    public const string Abierta = "abierta";
    public const string Resuelta = "resuelta";
    public const string Cerrada = "cerrada";
}

/// <summary>
/// Incidencia de un pedido (spec-005, CA-06): alta con estado «abierta»,
/// resolución con estado «resuelta» y cierre con estado «cerrada».
/// </summary>
public class Incidencia
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    public Guid PedidoId { get; set; }
    public Pedido Pedido { get; set; } = null!;
    public required string Tipo { get; set; }
    public required string Descripcion { get; set; }
    public string Estado { get; set; } = EstadosIncidencia.Abierta;
    public string? Resolucion { get; set; }
    public Guid CreadaPorId { get; set; }
    public UsuarioApp CreadaPor { get; set; } = null!;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public Guid? ResueltoPorId { get; set; }
    public UsuarioApp? ResueltoPor { get; set; }
    public DateTime? ResueltoEn { get; set; }
    public Guid? CerradoPorId { get; set; }
    public UsuarioApp? CerradoPor { get; set; }
    public DateTime? CerradoEn { get; set; }
}
