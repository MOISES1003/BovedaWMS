using System.Security.Claims;
using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Catalogo;

/// <summary>Edición de lotes del catálogo (spec-003); solo Administrador.</summary>
[ApiController]
[Route("api/v1/lotes")]
[Authorize(Roles = Roles.Administrador)]
public class LotesController(ICatalogoService catalogoService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Edita un lote; con `activo=false` lo desactiva (baja lógica).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(LoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(
        Guid id, EditarLoteRequest request, CancellationToken ct)
    {
        return Ok(await catalogoService.EditarLoteAsync(id, request, EmpresaActorId, ct));
    }
}
