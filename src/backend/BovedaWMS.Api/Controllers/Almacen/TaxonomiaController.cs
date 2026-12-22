using System.Security.Claims;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Almacen;

/// <summary>
/// Taxonomía lógica de zonas y puntos de la empresa (enmienda spec-002
/// 2026-12-22, docs/architecture/taxonomia.md). Lectura: roles internos;
/// escritura: solo Administrador; acotado a la empresa del token (R-12).
/// </summary>
[ApiController]
[Route("api/v1/taxonomia")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class TaxonomiaController(ITaxonomiaService taxonomiaService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Catálogo de la empresa: zonas (con sus puntos asignados) y todos los puntos.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(TaxonomiaDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(CancellationToken ct)
    {
        return Ok(await taxonomiaService.ObtenerTaxonomiaAsync(EmpresaActorId, ct));
    }

    /// <summary>Crea una zona de taxonomía.</summary>
    [HttpPost("zonas")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(TaxonomiaZonaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearZona(CrearTaxonomiaZonaRequest request, CancellationToken ct)
    {
        var dto = await taxonomiaService.CrearZonaAsync(request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Edita nombre y/o activo de una zona de taxonomía.</summary>
    [HttpPut("zonas/{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(TaxonomiaZonaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EditarZona(
        Guid id, EditarTaxonomiaZonaRequest request, CancellationToken ct)
    {
        return Ok(await taxonomiaService.EditarZonaAsync(id, request, EmpresaActorId, ct));
    }

    /// <summary>Crea un punto de taxonomía.</summary>
    [HttpPost("puntos")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(TaxonomiaPuntoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearPunto(CrearTaxonomiaPuntoRequest request, CancellationToken ct)
    {
        var dto = await taxonomiaService.CrearPuntoAsync(request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Edita código, nombre y/o activo de un punto de taxonomía.</summary>
    [HttpPut("puntos/{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(TaxonomiaPuntoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> EditarPunto(
        Guid id, EditarTaxonomiaPuntoRequest request, CancellationToken ct)
    {
        return Ok(await taxonomiaService.EditarPuntoAsync(id, request, EmpresaActorId, ct));
    }

    /// <summary>Asigna un punto a una zona de taxonomía (idempotente).</summary>
    [HttpPost("zonas/{id:guid}/puntos")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AsignarPunto(
        Guid id, AsignarTaxonomiaPuntoRequest request, CancellationToken ct)
    {
        await taxonomiaService.AsignarPuntoAZonaAsync(id, request.PuntoId, EmpresaActorId, ct);
        return NoContent();
    }

    /// <summary>Quita la asignación de un punto a una zona si ningún almacén la usa.</summary>
    [HttpDelete("zonas/{id:guid}/puntos/{puntoId:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> QuitarPunto(Guid id, Guid puntoId, CancellationToken ct)
    {
        await taxonomiaService.QuitarPuntoDeZonaAsync(id, puntoId, EmpresaActorId, ct);
        return NoContent();
    }
}
