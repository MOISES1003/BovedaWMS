using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Pedidos;

/// <summary>
/// Cliente de una empresa (spec-004): dato maestro mínimo para registrar
/// pedidos. No tiene cuenta de usuario (eso llega en spec-008).
/// </summary>
public class Cliente
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    /// <summary>Tipo de cliente: <c>persona</c> o <c>empresa</c>.</summary>
    public required string Tipo { get; set; }
    public required string Nombre { get; set; }
    public string? Email { get; set; }
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
