using Microsoft.Extensions.Primitives;

namespace BovedaWMS.Api.Seguridad;

/// <summary>
/// Cookie de sesión (ADR-0007): JWT en cookie HttpOnly. El frontend nunca lee
/// el token; el navegador lo envía solo y el backend lo rota en cada respuesta.
/// </summary>
public static class SesionCookie
{
    public const string Nombre = "boveda_sesion";
    public const string CabeceraExpiracion = "X-Sesion-Expira-En";
    private const string Prefijo = Nombre + "=";

    /// <summary>
    /// Escribe la cookie sustituyendo cualquier `Set-Cookie` previo de la misma
    /// sesión (p. ej. la rotación del middleware seguida de un reemisión del
    /// controlador en la misma respuesta).
    /// </summary>
    public static void Escribir(HttpContext context, string token, DateTime expiraEn)
    {
        var cabeceras = context.Response.Headers.SetCookie;
        if (cabeceras.Count > 0)
        {
            var restantes = cabeceras
                .Where(c => c is null || !c.StartsWith(Prefijo, StringComparison.Ordinal))
                .ToArray();
            if (restantes.Length == 0)
                context.Response.Headers.Remove("Set-Cookie");
            else
                context.Response.Headers.SetCookie = new StringValues(restantes);
        }

        context.Response.Cookies.Append(Nombre, token, Opciones(context, expiraEn));
    }

    public static void Borrar(HttpContext context) =>
        context.Response.Cookies.Delete(Nombre, Opciones(context));

    private static CookieOptions Opciones(HttpContext context, DateTime? expiraEn = null) => new()
    {
        HttpOnly = true,
        Secure = context.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Expires = expiraEn,
        IsEssential = true,
    };
}
