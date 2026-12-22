using BovedaWMS.Application.Trazabilidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Incidencias;

/// <summary>
/// Resolver y cerrar incidencias de pedidos (spec-005, CA-06); solo
/// Supervisor/Administrador.
/// </summary>
[ApiController]
[Route("api/v1/incidencias")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class IncidenciasController(ITrazabilidadService trazabilidadService) : ControllerBase
{
    private Guid EmpresaActorId => Actores.EmpresaActorId(this);

    private Guid UsuarioActorId => Actores.UsuarioActorId(this);

    private string ActorRol => Actores.ActorRol(this);

    /// <summary>Resuelve una incidencia (debe estar abierta) con su resolución.</summary>
    [HttpPost("{id:guid}/resolver")]
    [Authorize(Roles = Roles.Administrador + "," + Roles.Supervisor)]
    [ProducesResponseType(typeof(IncidenciaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Resolver(
        Guid id, ResolverIncidenciaRequest request, CancellationToken ct)
    {
        var dto = await trazabilidadService.ResolverIncidenciaAsync(
            id, request, EmpresaActorId, UsuarioActorId, ActorRol, ct);
        return Ok(dto);
    }

    /// <summary>Cierra una incidencia (debe estar abierta).</summary>
    [HttpPost("{id:guid}/cerrar")]
    [Authorize(Roles = Roles.Administrador + "," + Roles.Supervisor)]
    [ProducesResponseType(typeof(IncidenciaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cerrar(Guid id, CancellationToken ct)
    {
        var dto = await trazabilidadService.CerrarIncidenciaAsync(
            id, EmpresaActorId, UsuarioActorId, ActorRol, ct);
        return Ok(dto);
    }
}
