using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Almacen;

/// <summary>
/// Raíz de aislamiento (ADR-0003). No se siembra: la registra el primer
/// Administrador en el onboarding posterior al login (ADR-0006). La gestión
/// multi-empresa llega en Fase 3.
/// </summary>
public class Empresa
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public required string Nombre { get; set; }
    /// <summary>RUC de 11 dígitos, único entre empresas.</summary>
    public required string Ruc { get; set; }
    public required string Direccion { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    /// <summary>
    /// Minutos de inactividad tras los que la sesión caduca (ADR-0007).
    /// Lo configura el Administrador; 60 por defecto.
    /// </summary>
    public int MinutosInactividadSesion { get; set; } = 60;
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime ActualizadoEn { get; set; } = DateTime.UtcNow;
}
