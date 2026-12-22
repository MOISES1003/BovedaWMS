namespace BovedaWMS.Application.Identidad;

/// <summary>JWT emitido para una sesión y momento en que la sesión caduca por inactividad.</summary>
public record SesionEmitida(string Token, DateTime ExpiraEn, Guid SesionId);

/// <summary>
/// Sesión deslizante (ADR-0007). No existe refresh token: el JWT vive en una
/// cookie HttpOnly y cada petición autenticada lo renueva mientras la sesión
/// siga activa y dentro del tiempo de inactividad configurado por la empresa.
/// </summary>
public interface ISesionService
{
    /// <summary>Crea una sesión nueva (login o bootstrap) y emite su primer JWT.</summary>
    Task<SesionEmitida> CrearAsync(UsuarioDto usuario, CancellationToken ct = default);

    /// <summary>
    /// Valida el JWT recibido contra la sesión y rota el token. Lanza
    /// <see cref="AuthException"/> (401) si la sesión no existe, está revocada,
    /// superó la inactividad o el token ya no es aceptable.
    /// </summary>
    Task<SesionEmitida> RenovarAsync(
        Guid sesionId, string jti, Guid usuarioId, Guid? empresaId, CancellationToken ct = default);

    /// <summary>
    /// Reemite el JWT de una sesión activa con los claims actuales del usuario
    /// (p. ej. justo después del onboarding, que añade `empresaId`).
    /// </summary>
    Task<SesionEmitida> ReemitirAsync(Guid sesionId, Guid usuarioId, CancellationToken ct = default);

    Task RevocarAsync(Guid sesionId, CancellationToken ct = default);

    Task RevocarTodasAsync(Guid usuarioId, CancellationToken ct = default);
}

/// <summary>Límites del tiempo de inactividad configurable por el Administrador.</summary>
public static class SesionReglas
{
    public const int MinutosInactividadPorDefecto = 60;
    public const int MinutosInactividadMinimo = 5;
    public const int MinutosInactividadMaximo = 1440;
}
