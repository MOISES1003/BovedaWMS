using System.Security.Claims;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Almacen;

/// <summary>Zonas y ubicaciones de la empresa del token (spec-002). Lectura: roles internos; escritura: solo Administrador.</summary>
[ApiController]
[Route("api/v1/zonas")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class ZonasController(IAlmacenService almacenService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Edita una zona; con `activo=false` la desactiva (baja lógica).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(ZonaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(Guid id, EditarZonaRequest request, CancellationToken ct)
    {
        return Ok(await almacenService.EditarZonaAsync(id, request, EmpresaActorId, ct));
    }

    /// <summary>Ubicaciones de una zona de la empresa.</summary>
    [HttpGet("{id:guid}/ubicaciones")]
    [ProducesResponseType(typeof(IReadOnlyList<UbicacionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarUbicaciones(Guid id, CancellationToken ct)
    {
        return Ok(await almacenService.ListarUbicacionesAsync(id, EmpresaActorId, ct));
    }

    /// <summary>Crea una ubicación en una zona de la empresa.</summary>
    [HttpPost("{id:guid}/ubicaciones")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(UbicacionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearUbicacion(Guid id, CrearUbicacionRequest request, CancellationToken ct)
    {
        var dto = await almacenService.CrearUbicacionAsync(id, request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }
}
