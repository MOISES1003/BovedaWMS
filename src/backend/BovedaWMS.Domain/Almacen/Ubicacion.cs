using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Punto de almacenaje físico dentro de una zona / área (spec-002, tabla
/// `ubicaciones`). Referencia un punto de la taxonomía de la empresa
/// (enmienda 2026-12-22); el código visible sale de la taxonomía.
/// </summary>
public class Ubicacion
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid ZonaId { get; set; }
    public Zona Zona { get; set; } = null!;
    public Guid TaxonomiaPuntoId { get; set; }
    public TaxonomiaPunto TaxonomiaPunto { get; set; } = null!;
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
