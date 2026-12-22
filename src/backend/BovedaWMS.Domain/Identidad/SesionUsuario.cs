using BovedaWMS.Domain.Comun;

namespace BovedaWMS.Domain.Identidad;

/// <summary>
/// Sesión de usuario (ADR-0007): una fila por navegador/dispositivo. El JWT
/// viaja en una cookie HttpOnly; el backend guarda la sesión y los tokens
/// emitidos para poder revocarla y controlar la inactividad. No hay refresh
/// token: cada respuesta autenticada emite un JWT nuevo con 1 h de vida.
/// </summary>
public class SesionUsuario
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid UsuarioId { get; set; }
    public UsuarioApp Usuario { get; set; } = null!;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    public DateTime UltimaActividadEn { get; set; } = DateTime.UtcNow;
    /// <summary>Momento en que la sesión deja de ser válida si no hay actividad.</summary>
    public DateTime ExpiraEn { get; set; }
    public DateTime? RevocadoEn { get; set; }
    public string? RevocadoMotivo { get; set; }
    public ICollection<SesionToken> Tokens { get; set; } = [];
}

/// <summary>
/// JWT emitido dentro de una sesión. Se guarda solo el hash del `jti` (nunca
/// el token completo). La ventana de emisión permite aceptar peticiones
/// concurrentes que aún llevan un token recién sustituido.
/// </summary>
public class SesionToken
{
    public Guid Id { get; set; } = Identificador.Nuevo();
    public Guid SesionId { get; set; }
    public SesionUsuario Sesion { get; set; } = null!;
    public required string TokenHash { get; set; }
    public DateTime EmitidoEn { get; set; } = DateTime.UtcNow;
    public DateTime ExpiraEn { get; set; }
}
