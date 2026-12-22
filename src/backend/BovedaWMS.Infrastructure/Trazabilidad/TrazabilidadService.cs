using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Application.Trazabilidad;
using BovedaWMS.Domain.Identidad;
using BovedaWMS.Domain.Pedidos;
using BovedaWMS.Domain.Trazabilidad;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Trazabilidad;

/// <summary>
/// Incidencias de pedidos (spec-005, CA-06). El alta la registra un
/// Operario; la resolución y el cierre, Supervisor/Administrador. Toda
/// consulta se acota a la empresa (R-12).
/// </summary>
public class TrazabilidadService(BovedaWMSDbContext db) : ITrazabilidadService
{
    /// <inheritdoc />
    public async Task<IncidenciaDto> CrearIncidenciaAsync(
        Guid pedidoId, CrearIncidenciaRequest request, Guid empresaId,
        Guid usuarioId, string actorRol, CancellationToken ct = default)
    {
        var pedido = await db.Set<Pedido>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pedidoId && p.EmpresaId == empresaId, ct)
            ?? throw TrazabilidadException.NoEncontrado();

        var (tipo, descripcion) = ValidarDatosIncidencia(request);

        // CA-06: el alta de una incidencia la registra un Operario.
        if (actorRol != Roles.Operario)
            throw AuthException.SinPermiso(actorRol);

        var incidencia = new Incidencia
        {
            EmpresaId = empresaId,
            PedidoId = pedido.Id,
            Tipo = tipo,
            Descripcion = descripcion,
            Estado = EstadosIncidencia.Abierta,
            CreadaPorId = usuarioId,
            CreadoEn = DateTime.UtcNow,
        };

        db.Set<Incidencia>().Add(incidencia);
        await db.SaveChangesAsync(ct);
        return MapIncidencia(incidencia);
    }

    /// <inheritdoc />
    public async Task<IncidenciaDto> ResolverIncidenciaAsync(
        Guid incidenciaId, ResolverIncidenciaRequest request, Guid empresaId,
        Guid usuarioId, string actorRol, CancellationToken ct = default)
    {
        // Se carga con seguimiento porque se modifica la incidencia.
        var incidencia = await db.Set<Incidencia>()
            .FirstOrDefaultAsync(i => i.Id == incidenciaId && i.EmpresaId == empresaId, ct)
            ?? throw TrazabilidadException.NoEncontrado();

        if (incidencia.Estado != EstadosIncidencia.Abierta)
            throw TrazabilidadException.EstadoInvalido();

        if (string.IsNullOrWhiteSpace(request.Resolucion))
            throw TrazabilidadException.DatosInvalidos("La resolución es obligatoria.");

        // Solo Supervisor/Administrador resuelven una incidencia.
        if (actorRol != Roles.Supervisor && actorRol != Roles.Administrador)
            throw AuthException.SinPermiso(actorRol);

        incidencia.Estado = EstadosIncidencia.Resuelta;
        incidencia.Resolucion = request.Resolucion.Trim();
        incidencia.ResueltoPorId = usuarioId;
        incidencia.ResueltoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapIncidencia(incidencia);
    }

    /// <inheritdoc />
    public async Task<IncidenciaDto> CerrarIncidenciaAsync(
        Guid incidenciaId, Guid empresaId, Guid usuarioId, string actorRol,
        CancellationToken ct = default)
    {
        var incidencia = await db.Set<Incidencia>()
            .FirstOrDefaultAsync(i => i.Id == incidenciaId && i.EmpresaId == empresaId, ct)
            ?? throw TrazabilidadException.NoEncontrado();

        if (incidencia.Estado != EstadosIncidencia.Abierta)
            throw TrazabilidadException.EstadoInvalido();

        // Solo Supervisor/Administrador cierran una incidencia.
        if (actorRol != Roles.Supervisor && actorRol != Roles.Administrador)
            throw AuthException.SinPermiso(actorRol);

        incidencia.Estado = EstadosIncidencia.Cerrada;
        incidencia.CerradoPorId = usuarioId;
        incidencia.CerradoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapIncidencia(incidencia);
    }

    /// <inheritdoc />
    public async Task<PagedResult<IncidenciaDto>> ListarIncidenciasAsync(
        Guid pedidoId, Guid empresaId, int page, int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var existe = await db.Set<Pedido>()
            .AsNoTracking()
            .AnyAsync(p => p.Id == pedidoId && p.EmpresaId == empresaId, ct);
        if (!existe)
            throw TrazabilidadException.NoEncontrado();

        var query = db.Set<Incidencia>()
            .AsNoTracking()
            .Where(i => i.PedidoId == pedidoId)
            .OrderBy(i => i.CreadoEn)
            .ThenBy(i => i.Id);

        var total = await query.CountAsync(ct);
        var incidencias = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<IncidenciaDto>(
            incidencias.Select(MapIncidencia).ToList(), total, page, pageSize);
    }

    private static (string Tipo, string Descripcion) ValidarDatosIncidencia(CrearIncidenciaRequest request)
    {
        var tipo = request.Tipo?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(tipo))
            throw TrazabilidadException.DatosInvalidos("El tipo de la incidencia es obligatorio.");
        if (tipo.Length > 50)
            throw TrazabilidadException.DatosInvalidos("El tipo de la incidencia supera 50 caracteres.");

        var descripcion = request.Descripcion?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(descripcion))
            throw TrazabilidadException.DatosInvalidos("La descripción de la incidencia es obligatoria.");
        if (descripcion.Length > 1000)
            throw TrazabilidadException.DatosInvalidos("La descripción de la incidencia supera 1000 caracteres.");

        return (tipo, descripcion);
    }

    private static IncidenciaDto MapIncidencia(Incidencia i) => new(
        i.Id, i.PedidoId, i.Tipo, i.Descripcion, i.Estado, i.Resolucion,
        i.CreadaPorId, i.CreadoEn, i.ResueltoPorId, i.ResueltoEn, i.CerradoPorId, i.CerradoEn);
}
