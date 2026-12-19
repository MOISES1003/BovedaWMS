using System.Security.Claims;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Almacen;

/// <summary>Empresa actual y árbol de estructura (spec-002). Solo roles internos, siempre la empresa del token (R-12).</summary>
[ApiController]
[Route("api/v1")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class EmpresaController(IAlmacenService almacenService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_NO_RESUELTA", "El token no identifica una empresa.", 403);

    /// <summary>Empresa del usuario autenticado.</summary>
    [HttpGet("empresa/actual")]
    [ProducesResponseType(typeof(EmpresaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actual(CancellationToken ct)
    {
        return Ok(await almacenService.ObtenerEmpresaActualAsync(EmpresaActorId, ct));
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
