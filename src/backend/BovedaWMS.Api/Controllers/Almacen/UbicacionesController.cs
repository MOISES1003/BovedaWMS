using System.Security.Claims;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Almacen;

/// <summary>Ubicaciones de la empresa del token (spec-002). Lectura: roles internos; escritura: solo Administrador.</summary>
[ApiController]
[Route("api/v1/ubicaciones")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class UbicacionesController(IAlmacenService almacenService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Edita una ubicación; con `activo=false` la desactiva (baja lógica).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(UbicacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(Guid id, EditarUbicacionRequest request, CancellationToken ct)
    {
        return Ok(await almacenService.EditarUbicacionAsync(id, request, EmpresaActorId, ct));
    }
}
