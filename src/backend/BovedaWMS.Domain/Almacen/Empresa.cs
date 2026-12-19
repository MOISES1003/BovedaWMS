namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Raíz de aislamiento (ADR-0003). En el MVP existe una sola empresa
/// («Empresa Principal»); la gestión multi-empresa llega en Fase 3.
/// </summary>
public class Empresa
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Nombre { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
