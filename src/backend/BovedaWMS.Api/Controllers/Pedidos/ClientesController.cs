using System.Security.Claims;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Pedidos;

/// <summary>
/// Clientes como dato maestro (spec-004). Lectura: roles internos; alta y
/// edición: Supervisor/Administrador. Sin cuenta de usuario (spec-008).
/// </summary>
[ApiController]
[Route("api/v1/clientes")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class ClientesController(IPedidosService pedidosService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Lista paginada de clientes de la empresa (búsqueda por nombre, email o teléfono).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ClienteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await pedidosService.ListarClientesAsync(
            EmpresaActorId, search, page, pageSize, ct));
    }

    /// <summary>Crea un cliente (nombre y tipo obligatorios).</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Administrador + "," + Roles.Supervisor)]
    [ProducesResponseType(typeof(ClienteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Crear(CrearClienteRequest request, CancellationToken ct)
    {
        var dto = await pedidosService.CrearClienteAsync(request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Edita un cliente de la empresa.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Administrador + "," + Roles.Supervisor)]
    [ProducesResponseType(typeof(ClienteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(
        Guid id, EditarClienteRequest request, CancellationToken ct)
    {
        return Ok(await pedidosService.EditarClienteAsync(id, request, EmpresaActorId, ct));
    }
}
