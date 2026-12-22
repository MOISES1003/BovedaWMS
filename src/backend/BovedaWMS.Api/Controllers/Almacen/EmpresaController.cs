using System.Security.Claims;
using BovedaWMS.Api.Seguridad;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Almacen;

/// <summary>
/// Empresa actual, onboarding de la empresa y árbol de estructura (spec-002).
/// Los endpoints internos usan siempre la empresa del token (R-12).
/// </summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class EmpresaController(
    IAlmacenService almacenService,
    IOnboardingService onboardingService,
    ISesionService sesionService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    private Guid UsuarioActorId =>
        Guid.TryParse(
            User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id)
            ? id
            : throw AuthException.SesionInvalida();

    /// <summary>
    /// Onboarding (ADR-0006): el Administrador sin empresa la registra antes
    /// de entrar al dashboard. Si ya tiene empresa → 409.
    /// </summary>
    [HttpPost("empresa")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(CrearEmpresaRequest request, CancellationToken ct)
    {
        var dto = await onboardingService.RegistrarEmpresaAsync(request, UsuarioActorId, ct);

        // El JWT de esta petición aún no trae `empresaId`: se reemite la sesión
        // en la misma respuesta para que la siguiente consulta ya entre al panel.
        if (Guid.TryParse(User.FindFirstValue("sid"), out var sesionId))
        {
            var emitida = await sesionService.ReemitirAsync(sesionId, UsuarioActorId, ct);
            SesionCookie.Escribir(HttpContext, emitida.Token, emitida.ExpiraEn);
            Response.Headers[SesionCookie.CabeceraExpiracion] = emitida.ExpiraEn.ToString("O");
        }

        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Empresa del usuario autenticado.</summary>
    [HttpGet("empresa/actual")]
    [ProducesResponseType(typeof(EmpresaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actual(CancellationToken ct)
    {
        return Ok(await almacenService.ObtenerEmpresaActualAsync(EmpresaActorId, ct));
    }

    /// <summary>
    /// Configura el tiempo de inactividad de las sesiones de la empresa
    /// (solo Administrador; 5–1440 minutos, ADR-0007).
    /// </summary>
    [HttpPut("empresa/actual/sesion")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(EmpresaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfigurarSesion(
        ConfigurarSesionRequest request, CancellationToken ct)
    {
        return Ok(await almacenService.ConfigurarSesionAsync(EmpresaActorId, request, ct));
    }

    /// <summary>Árbol empresa → almacenes → zonas → ubicaciones (incluye inactivos con su marca).</summary>
    [HttpGet("estructura")]
    [ProducesResponseType(typeof(EstructuraDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Estructura(CancellationToken ct)
    {
        return Ok(await almacenService.ObtenerEstructuraAsync(EmpresaActorId, ct));
    }
}
