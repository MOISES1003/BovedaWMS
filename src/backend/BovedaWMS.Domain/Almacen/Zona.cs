using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Zona / área física dentro de un almacén (spec-002). Referencia una zona
/// de la taxonomía de la empresa (enmienda 2026-12-22); el nombre visible
/// sale de la taxonomía y no se duplica aquí.
/// </summary>
public class Zona
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid AlmacenId { get; set; }
    public Almacen Almacen { get; set; } = null!;
    public Guid TaxonomiaZonaId { get; set; }
    public TaxonomiaZona TaxonomiaZona { get; set; } = null!;
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<Ubicacion> Ubicaciones { get; set; } = [];
}
