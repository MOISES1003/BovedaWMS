using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Zona lógica de la taxonomía de una empresa (enmienda spec-002 2026-12-22).
/// Compartida por todos los almacenes; la estructura física la referencia.
/// </summary>
public class TaxonomiaZona
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;
    public required string Nombre { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<TaxonomiaZonaPunto> ZonaPuntos { get; set; } = [];
    public ICollection<Zona> ZonasFisicas { get; set; } = [];
}

/// <summary>
/// Punto de almacenaje lógico de la taxonomía de una empresa. Código único
/// normalizado a mayúsculas; puede pertenecer a varias zonas de taxonomía.
/// </summary>
public class TaxonomiaPunto
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Empresa Empresa { get; set; } = null!;
    public required string Codigo { get; set; }
    public string? Nombre { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<TaxonomiaZonaPunto> ZonaPuntos { get; set; } = [];
}

/// <summary>Asignación explícita zona-punto de la taxonomía (un punto en varias zonas).</summary>
public class TaxonomiaZonaPunto
{
    public Guid TaxonomiaZonaId { get; set; }
    public TaxonomiaZona TaxonomiaZona { get; set; } = null!;
    public Guid TaxonomiaPuntoId { get; set; }
    public TaxonomiaPunto TaxonomiaPunto { get; set; } = null!;
}
