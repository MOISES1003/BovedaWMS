using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Catalogo;

/// <summary>
/// Producto del catálogo de una empresa (spec-003). El SKU lo define el
/// usuario (no se genera) y es único por empresa. Baja lógica con
/// <c>Activo</c>: nunca se borra si otros datos lo referencian.
/// </summary>
public class Producto
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    public required string Sku { get; set; }
    public required string Nombre { get; set; }
    public string? Descripcion { get; set; }
    /// <summary>Unidad maestra configurada y activa en la empresa (ADR-0009).</summary>
    public Guid UnidadMedidaId { get; set; }
    public UnidadMedida UnidadMedida { get; set; } = null!;
    /// <summary>Dato informativo/de búsqueda (R-10); no es único ni se lee con lector en Fase 1.</summary>
    public string? CodigoBarras { get; set; }
    public bool RequiereLote { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;

    public ICollection<Lote> Lotes { get; set; } = [];
}

/// <summary>
/// Lote de un producto (spec-003). Código único por producto y empresa;
/// fechas de elaboración y vencimiento opcionales. El lote es opcional en
/// esta fase (R-07) y su vencimiento solo se muestra, no bloquea movimientos.
/// </summary>
public class Lote
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    public Guid ProductoId { get; set; }
    public Producto Producto { get; set; } = null!;
    public required string Codigo { get; set; }
    public DateOnly? FechaElaboracion { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
