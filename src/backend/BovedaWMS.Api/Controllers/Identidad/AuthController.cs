using System.Security.Claims;
using BovedaWMS.Application.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Identidad;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    public const string RefreshCookieName = "boveda_refresh";
    private const string RefreshCookiePath = "/api/v1/auth";

    /// <summary>Bootstrap: crea el primer Administrador solo si no hay usuarios (luego responde 409).</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegistrarPrimerUsuario(
        RegistrarPrimerUsuarioRequest request, CancellationToken ct)
    {
        var result = await authService.RegistrarPrimerUsuarioAsync(request, ct);
        return Emitir(result);
    }

    /// <summary>Inicia sesión con correo y contraseña; devuelve JWT y cookie de refresh.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginPasswordAsync(request, ct);
        return Emitir(result);
    }

    /// <summary>Inicia sesión con Google; vincula la cuenta por correo verificado (o crea el primer Administrador si el sistema está vacío).</summary>
    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> LoginGoogle(GoogleLoginRequest request, CancellationToken ct)
    {
        var result = await authService.LoginGoogleAsync(request.IdToken, ct);
        return Emitir(result);
    }

    /// <summary>Renueva el JWT rotando la cookie de refresh.</summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        var raw = Request.Cookies.TryGetValue(RefreshCookieName, out var value) ? value : null;
        if (string.IsNullOrWhiteSpace(raw))
            throw AuthException.SesionInvalida();

        var result = await authService.RefreshAsync(raw, ct);
        return Emitir(result);
    }

    /// <summary>Cierra la sesión: revoca el refresh token y borra la cookie.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        var raw = Request.Cookies.TryGetValue(RefreshCookieName, out var value) ? value : null;
        await authService.RevokeAsync(raw, ct);
        Response.Cookies.Delete(RefreshCookieName, CookieOptionsRefresh());
        return NoContent();
    }

    /// <summary>Usuario autenticado actual (rol y empresa del token).</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var usuarioId = Guid.Parse(
            User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await authService.GetMeAsync(usuarioId, ct));
    }

    private IActionResult Emitir(AuthResultado result)
    {
        Response.Cookies.Append(RefreshCookieName, result.RefreshTokenRaw, CookieOptionsRefresh(result.RefreshExpiresAt));
        return Ok(new AuthResponseDto(result.AccessToken, result.ExpiresAt, result.Usuario));
    }

    private CookieOptions CookieOptionsRefresh(DateTime? expiresAt = null) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = RefreshCookiePath,
        Expires = expiresAt,
        IsEssential = true,
    };
}
