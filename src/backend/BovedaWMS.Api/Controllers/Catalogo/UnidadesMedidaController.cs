using System.Security.Claims;
using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Catalogo;

/// <summary>
/// Unidades de medida maestras y configuración por empresa (ADR-0009).
/// El catálogo maestro se expone al Administrador incluso sin empresa para
/// alimentar el onboarding; la configuración se acota a la empresa del token.
/// </summary>
[ApiController]
[Route("api/v1/unidades-medida")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class UnidadesMedidaController(IUnidadesMedidaService unidadesService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Catálogo maestro global; disponible para el Administrador también sin empresa.</summary>
    [HttpGet("maestras")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(IReadOnlyList<UnidadMedidaMaestraDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMaestras(CancellationToken ct)
    {
        return Ok(await unidadesService.ListarMaestrasAsync(ct));
    }

    /// <summary>Unidades configuradas por la empresa del token.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UnidadMedidaEmpresaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarEmpresa(CancellationToken ct)
    {
        return Ok(await unidadesService.ListarEmpresaAsync(EmpresaActorId, ct));
    }

    /// <summary>Upsert de la configuración de la empresa para una unidad maestra.</summary>
    [HttpPut("{unidadMedidaId:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(UnidadMedidaEmpresaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Configurar(
        Guid unidadMedidaId, ConfigurarUnidadMedidaRequest request, CancellationToken ct)
    {
        return Ok(await unidadesService.ConfigurarAsync(
            unidadMedidaId, request, EmpresaActorId, ct));
    }
}
