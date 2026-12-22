using System.Security.Claims;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Pedidos;

/// <summary>
/// Pedidos manuales de la empresa del token (spec-004). Lectura: roles
/// internos; alta/edición: Supervisor/Administrador. Las transiciones de
/// estado llegan en spec-005.
/// </summary>
[ApiController]
[Route("api/v1/pedidos")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class PedidosController(IPedidosService pedidosService) : ControllerBase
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
            : throw new AuthException("SESION_INVALIDA", "Sesión sin usuario válido.", 401);

    private string ActorRol =>
        User.FindFirstValue(ClaimTypes.Role) ?? Roles.Supervisor;

    /// <summary>Lista paginada de pedidos (filtros estado, almacén, cliente y búsqueda).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PedidoResumenDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? estado,
        [FromQuery] Guid? almacenId,
        [FromQuery] Guid? clienteId,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await pedidosService.ListarPedidosAsync(
            EmpresaActorId, estado, almacenId, clienteId, search, page, pageSize, ct));
    }

    /// <summary>Detalle de un pedido con sus líneas.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        return Ok(await pedidosService.ObtenerPedidoAsync(id, EmpresaActorId, ct));
    }

    /// <summary>Crea un pedido manual; nace en «Registrado» con su evento inicial.</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Administrador + "," + Roles.Supervisor)]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearPedidoRequest request, CancellationToken ct)
    {
        var dto = await pedidosService.CrearPedidoAsync(
            request, EmpresaActorId, UsuarioActorId, ActorRol, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Edita un pedido solo mientras está en «Registrado» (409 si no).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Administrador + "," + Roles.Supervisor)]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(
        Guid id, EditarPedidoRequest request, CancellationToken ct)
    {
        return Ok(await pedidosService.EditarPedidoAsync(id, request, EmpresaActorId, ct));
    }
}
