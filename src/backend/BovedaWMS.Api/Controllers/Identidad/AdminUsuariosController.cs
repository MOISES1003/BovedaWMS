using System.Security.Claims;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Identidad;

/// <summary>Administración de usuarios (solo Administrador, acotado a su empresa).</summary>
[ApiController]
[Route("api/v1/admin/usuarios")]
[Authorize(Roles = Roles.Administrador)]
public class AdminUsuariosController(IAdminUsuariosService adminService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Crea un usuario en la empresa del Administrador, con el rol indicado.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(CrearUsuarioRequest request, CancellationToken ct)
    {
        var dto = await adminService.CrearAsync(request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Lista usuarios de la empresa (búsqueda por nombre/correo, paginado).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UsuarioDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        return Ok(await adminService.ListarAsync(EmpresaActorId, search, page, pageSize, ct));
    }

    /// <summary>Deshabilita un usuario y revoca todas sus sesiones.</summary>
    [HttpPost("{id:guid}/deshabilitar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deshabilitar(Guid id, CancellationToken ct)
    {
        await adminService.DeshabilitarAsync(id, EmpresaActorId, ct);
        return NoContent();
    }

    /// <summary>Restablece la contraseña de un usuario y revoca sus sesiones.</summary>
    [HttpPost("{id:guid}/restablecer-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RestablecerPassword(
        Guid id, RestablecerPasswordRequest request, CancellationToken ct)
    {
        await adminService.RestablecerPasswordAsync(id, EmpresaActorId, request.NuevaPassword, ct);
        return NoContent();
    }
}
