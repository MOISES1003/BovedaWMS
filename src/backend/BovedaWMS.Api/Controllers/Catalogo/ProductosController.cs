using System.Security.Claims;
using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Catalogo;

/// <summary>
/// Catálogo de productos y lotes de la empresa del token (spec-003).
/// Lectura: roles internos; escritura: solo Administrador.
/// </summary>
[ApiController]
[Route("api/v1/productos")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class ProductosController(ICatalogoService catalogoService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Lista paginada del catálogo (búsqueda por nombre/SKU/código de barras; incluye inactivos salvo filtro).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProductoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? search,
        [FromQuery] bool? activo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await catalogoService.ListarProductosAsync(
            EmpresaActorId, search, activo, page, pageSize, ct));
    }

    /// <summary>Búsqueda rápida para formularios (solo productos activos, top 20).</summary>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Buscar(
        [FromQuery] string? q,
        [FromQuery] int limite = 20,
        CancellationToken ct = default)
    {
        return Ok(await catalogoService.BuscarProductosAsync(EmpresaActorId, q, limite, ct));
    }

    /// <summary>Detalle de un producto de la empresa.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        return Ok(await catalogoService.ObtenerProductoAsync(id, EmpresaActorId, ct));
    }

    /// <summary>Crea un producto del catálogo (SKU único por empresa).</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(CrearProductoRequest request, CancellationToken ct)
    {
        var dto = await catalogoService.CrearProductoAsync(request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Edita un producto; con `activo=false` lo desactiva (baja lógica).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(ProductoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(
        Guid id, EditarProductoRequest request, CancellationToken ct)
    {
        return Ok(await catalogoService.EditarProductoAsync(id, request, EmpresaActorId, ct));
    }

    /// <summary>Lotes de un producto de la empresa.</summary>
    [HttpGet("{id:guid}/lotes")]
    [ProducesResponseType(typeof(IReadOnlyList<LoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarLotes(Guid id, CancellationToken ct)
    {
        return Ok(await catalogoService.ListarLotesAsync(id, EmpresaActorId, ct));
    }

    /// <summary>Crea un lote del producto (código único por producto y empresa).</summary>
    [HttpPost("{id:guid}/lotes")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(LoteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearLote(
        Guid id, CrearLoteRequest request, CancellationToken ct)
    {
        var dto = await catalogoService.CrearLoteAsync(id, request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }
}
