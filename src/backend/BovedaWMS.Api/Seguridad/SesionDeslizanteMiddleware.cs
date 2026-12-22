using System.Security.Claims;
using BovedaWMS.Application.Identidad;

namespace BovedaWMS.Api.Seguridad;

/// <summary>
/// Sesión deslizante (ADR-0007): en cada petición autenticada valida la sesión
/// en servidor, registra actividad y emite un JWT nuevo de 1 h en la cookie
/// HttpOnly. Si la sesión caducó por inactividad o está revocada, lanza
/// AuthException y el middleware de errores responde 401 con ProblemDetails.
/// </summary>
public class SesionDeslizanteMiddleware(RequestDelegate next)
{
    public const string ItemKey = "BovedaWMS.SesionEmitida";

    public async Task InvokeAsync(HttpContext context, ISesionService sesiones)
    {
        if (context.User.Identity?.IsAuthenticated == true && !SeOmite(context.Request.Path))
        {
            var sidRaw = context.User.FindFirstValue("sid");
            var jti = context.User.FindFirstValue("jti");
            var subRaw = context.User.FindFirstValue("sub")
                ?? context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var empresaRaw = context.User.FindFirstValue("empresaId");

            if (!Guid.TryParse(sidRaw, out var sid) ||
                !Guid.TryParse(subRaw, out var usuarioId) ||
                string.IsNullOrWhiteSpace(jti))
            {
                throw AuthException.SesionInvalida();
            }

            Guid? empresaId = Guid.TryParse(empresaRaw, out var empresa) ? empresa : null;
            var emitida = await sesiones.RenovarAsync(
                sid, jti, usuarioId, empresaId, context.RequestAborted);

            SesionCookie.Escribir(context, emitida.Token, emitida.ExpiraEn);
            context.Response.Headers[SesionCookie.CabeceraExpiracion] =
                emitida.ExpiraEn.ToString("O");
            context.Items[ItemKey] = emitida;
        }

        await next(context);
    }

    /// <summary>Rutas de entrada y salida: no rotan sesión (login aún no la tiene; logout la revoca).</summary>
    private static bool SeOmite(PathString path) =>
        path.StartsWithSegments("/api/v1/auth/login") ||
        path.StartsWithSegments("/api/v1/auth/google") ||
        path.StartsWithSegments("/api/v1/auth/register") ||
        path.StartsWithSegments("/api/v1/auth/logout");
}
