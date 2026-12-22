using System.Security.Claims;
using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Identidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BovedaWMS.Api.Controllers.Almacen;

/// <summary>Almacenes de la empresa del token (spec-002). Lectura: roles internos; escritura: solo Administrador.</summary>
[ApiController]
[Route("api/v1/almacenes")]
[Authorize(Roles = "Administrador,Supervisor,Operario")]
public class AlmacenesController(IAlmacenService almacenService) : ControllerBase
{
    private Guid EmpresaActorId =>
        Guid.TryParse(User.FindFirstValue("empresaId"), out var id)
            ? id
            : throw new AuthException("EMPRESA_PENDIENTE", "La cuenta aún no tiene empresa registrada.", 403);

    /// <summary>Lista almacenes de la empresa (búsqueda por código/nombre, paginado).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AlmacenDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        return Ok(await almacenService.ListarAlmacenesAsync(EmpresaActorId, search, page, pageSize, ct));
    }

    /// <summary>Detalle de un almacén de la empresa.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AlmacenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        return Ok(await almacenService.ObtenerAlmacenAsync(id, EmpresaActorId, ct));
    }

    /// <summary>Crea un almacén y siembra su zona «General» con la ubicación «GENERAL».</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(AlmacenDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(CrearAlmacenRequest request, CancellationToken ct)
    {
        var dto = await almacenService.CrearAlmacenAsync(request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }

    /// <summary>Edita un almacén; con `activo=false` lo desactiva (baja lógica).</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(AlmacenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Editar(Guid id, EditarAlmacenRequest request, CancellationToken ct)
    {
        return Ok(await almacenService.EditarAlmacenAsync(id, request, EmpresaActorId, ct));
    }

    /// <summary>Zonas de un almacén de la empresa.</summary>
    [HttpGet("{id:guid}/zonas")]
    [ProducesResponseType(typeof(IReadOnlyList<ZonaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarZonas(Guid id, CancellationToken ct)
    {
        return Ok(await almacenService.ListarZonasAsync(id, EmpresaActorId, ct));
    }

    /// <summary>Crea una zona en un almacén de la empresa.</summary>
    [HttpPost("{id:guid}/zonas")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(typeof(ZonaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CrearZona(Guid id, CrearZonaRequest request, CancellationToken ct)
    {
        var dto = await almacenService.CrearZonaAsync(id, request, EmpresaActorId, ct);
        return StatusCode(StatusCodes.Status201Created, dto);
    }
}
