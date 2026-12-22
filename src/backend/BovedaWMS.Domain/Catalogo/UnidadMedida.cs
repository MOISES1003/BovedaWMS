using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Catalogo;

/// <summary>
/// Unidad de medida del catálogo maestro global (ADR-0009): una sola fuente
/// de códigos, guía de uso y valores recomendados. Se garantiza al arrancar
/// la API por código, con UUID v7 generados y sin HasData.
/// </summary>
public class UnidadMedida
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public required string Codigo { get; set; }
    public required string Nombre { get; set; }
    /// <summary>Guía de uso visible en onboarding y en la pantalla de unidades.</summary>
    public required string Descripcion { get; set; }
    public bool AdmiteDecimales { get; set; }
    public int DecimalesSugeridos { get; set; }
    public decimal CantidadMinimaSugerida { get; set; }
    public decimal IncrementoSugerido { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Configuración de una unidad maestra para una empresa (ADR-0009):
/// decimales (0-3), cantidad mínima, incremento y baja lógica.
/// </summary>
public class EmpresaUnidadMedida
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid EmpresaId { get; set; }
    public Domain.Almacen.Empresa Empresa { get; set; } = null!;
    public Guid UnidadMedidaId { get; set; }
    public UnidadMedida UnidadMedida { get; set; } = null!;
    public int Decimales { get; set; }
    public decimal CantidadMinima { get; set; }
    public decimal Incremento { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
