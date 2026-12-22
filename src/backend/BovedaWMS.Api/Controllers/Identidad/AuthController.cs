using System.Security.Claims;
using BovedaWMS.Api.Seguridad;
using BovedaWMS.Application.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Identidad;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService authService, ISesionService sesionService) : ControllerBase
{
    /// <summary>Bootstrap: crea el primer Administrador solo si no hay usuarios (luego responde 409).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarPrimerUsuario(
        RegistrarPrimerUsuarioRequest request, CancellationToken ct)
    {
        var result = await authService.RegistrarPrimerUsuarioAsync(request, ct);
        return Emitir(result);
    }

    /// <summary>Inicia sesión con correo y contraseña; entrega el JWT en cookie HttpOnly.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginPasswordAsync(request, ct);
        return Emitir(result);
    }

    /// <summary>Inicia sesión con Google; vincula la cuenta por correo verificado (o crea el primer Administrador si el sistema está vacío).</summary>
    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LoginGoogle(GoogleLoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginGoogleAsync(request.IdToken, ct);
        return Emitir(result);
    }

    /// <summary>
    /// Cierra la sesión actual: revoca la sesión en servidor y borra la cookie.
    /// No cierra la cuenta de Google ni otras sesiones del usuario.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true &&
            Guid.TryParse(User.FindFirstValue("sid"), out var sesionId))
        {
            await sesionService.RevocarAsync(sesionId, ct);
        }

        SesionCookie.Borrar(HttpContext);
        return NoContent();
    }

    /// <summary>
    /// Cierra la sesión en todos los dispositivos del usuario. Solo afecta las
    /// sesiones de BovedaWMS; la sesión de Google (u otros servicios) no se toca.
    /// </summary>
    [HttpPost("logout-all")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LogoutAll(CancellationToken ct)
    {
        var usuarioId = Guid.Parse(
            User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await sesionService.RevocarTodasAsync(usuarioId, ct);
        SesionCookie.Borrar(HttpContext);
        return NoContent();
    }

    /// <summary>Usuario autenticado actual (rol y empresa) y fin de la sesión deslizante.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(SesionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var usuarioId = Guid.Parse(
            User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var sesion = HttpContext.Items[SesionDeslizanteMiddleware.ItemKey] as SesionEmitida
            ?? throw AuthException.SesionInvalida();
        var usuario = await authService.GetMeAsync(usuarioId, ct);
        return Ok(new SesionDto(sesion.ExpiraEn, usuario));
    }

    private IActionResult Emitir(AuthResultado result)
    {
        SesionCookie.Escribir(HttpContext, result.Token, result.ExpiraEn);
        return Ok(new SesionDto(result.ExpiraEn, result.Usuario));
    }
}
