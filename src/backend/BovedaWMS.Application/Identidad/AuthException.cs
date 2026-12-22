namespace BovedaWMS.Application.Identidad;

/// <summary>Error de autenticación/autorización con código estable para ProblemDetails (api-rest.md).</summary>
public class AuthException(string code, string message, int httpStatus = 401) : Exception(message)
{
    public string Code { get; } = code;
    public int HttpStatus { get; } = httpStatus;

    public static AuthException CredencialesInvalidas() =>
        new("CREDENCIALES_INVALIDAS", "Correo o contraseña incorrectos.");

    public static AuthException SesionInvalida() =>
        new("SESION_INVALIDA", "La sesión no es válida o caducó; inicia sesión de nuevo.");

    public static AuthException SesionExpirada() =>
        new("SESION_EXPIRADA", "La sesión expiró por inactividad; inicia sesión de nuevo.");

    public static AuthException CuentaDeshabilitada() =>
        new("CUENTA_DESHABILITADA", "Esta cuenta está deshabilitada. Contacta al Administrador.");

    public static AuthException SinCuentaVinculada() =>
        new("SIN_CUENTA_VINCULADA", "No existe una cuenta con este correo. Contacta al Administrador.");

    public static AuthException SinPermiso(string actorRol) =>
        new("SIN_PERMISO", $"El rol «{actorRol}» no tiene permiso para esta operación.", 403);
}
