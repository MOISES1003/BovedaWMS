using BovedaWMS.Application.Common;
using BovedaWMS.Application.Pedidos;
using BovedaWMS.Application.Trazabilidad;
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
public class PedidosController(IPedidosService pedidosService, ITrazabilidadService trazabilidadService) : ControllerBase
{
    private Guid EmpresaActorId => Actores.EmpresaActorId(this);

    private Guid UsuarioActorId => Actores.UsuarioActorId(this);

    private string ActorRol => Actores.ActorRol(this);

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

    /// <summary>Cambia el estado del pedido siguiendo la tabla de transiciones y el actor (R-09).</summary>
    [HttpPost("{id:guid}/transiciones")]
    [ProducesResponseType(typeof(PedidoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Transicionar(
        Guid id, TransaccionPedidoRequest request, CancellationToken ct)
    {
        var dto = await pedidosService.TransicionarEstadoAsync(
            id, request, EmpresaActorId, UsuarioActorId, ActorRol, ct);
        return Ok(dto);
    }

    /// <summary>Línea de tiempo (eventos) del pedido, ordenada por fecha (CA-05).</summary>
    [HttpGet("{id:guid}/eventos")]
    [ProducesResponseType(typeof(PagedResult<EventoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eventos(
        Guid id, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        return Ok(await pedidosService.ObtenerEventosAsync(id, EmpresaActorId, page, pageSize, ct));
    }

    /// <summary>Lista paginada de incidencias de un pedido.</summary>
    [HttpGet("{id:guid}/incidencias")]
    [ProducesResponseType(typeof(PagedResult<IncidenciaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarIncidencias(
        Guid id, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        return Ok(await trazabilidadService.ListarIncidenciasAsync(id, EmpresaActorId, page, pageSize, ct));
    }

    /// <summary>Registra una incidencia de un pedido; solo Operario (CA-06).</summary>
    [HttpPost("{id:guid}/incidencias")]
    [Authorize(Roles = Roles.Operario)]
    [ProducesResponseType(typeof(IncidenciaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CrearIncidencia(
        Guid id, CrearIncidenciaRequest request, CancellationToken ct)
    {
        var dto = await trazabilidadService.CrearIncidenciaAsync(
            id, request, EmpresaActorId, UsuarioActorId, ActorRol, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }
}
