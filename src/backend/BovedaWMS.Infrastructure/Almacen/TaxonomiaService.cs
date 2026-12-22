using BovedaWMS.Application.Almacen;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Almacen;

/// <summary>
/// Taxonomía lógica de zonas y puntos por empresa (enmienda spec-002
/// 2026-12-22). Toda operación se acota a la empresa del token (R-12); un id
/// de otra empresa responde 404 sin revelar existencia.
/// </summary>
public class TaxonomiaService(BovedaWMSDbContext db) : ITaxonomiaService
{
    public async Task<TaxonomiaDto> ObtenerTaxonomiaAsync(
        Guid empresaId, CancellationToken ct = default)
    {
        var zonas = await db.Set<TaxonomiaZona>()
            .AsNoTracking()
            .Where(z => z.EmpresaId == empresaId)
            .Include(z => z.ZonaPuntos)
                .ThenInclude(zp => zp.TaxonomiaPunto)
            .ToListAsync(ct);

        var puntos = await db.Set<TaxonomiaPunto>()
            .AsNoTracking()
            .Where(p => p.EmpresaId == empresaId)
            .OrderBy(p => p.Codigo)
            .ToListAsync(ct);

        return new TaxonomiaDto(
            zonas
                .OrderBy(z => z.Nombre)
                .Select(z => new TaxonomiaZonaDto(
                    z.Id,
                    z.Nombre,
                    z.Activo,
                    z.CreadoEn,
                    z.ActualizadoEn,
                    z.ZonaPuntos
                        .Select(zp => zp.TaxonomiaPunto)
                        .Where(p => p.EmpresaId == empresaId)
                        .OrderBy(p => p.Codigo)
                        .Select(MapPunto)
                        .ToList()))
                .ToList(),
            puntos.Select(MapPunto).ToList());
    }

    public async Task<TaxonomiaZonaDto> CrearZonaAsync(
        CrearTaxonomiaZonaRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var nombre = NormalizarNombre(request.Nombre, "el nombre de la zona de taxonomía");

        if (await ExisteZonaConNombreAsync(empresaId, nombre, excluirId: null, ct))
            throw AlmacenException.TaxonomiaZonaDuplicada(nombre);

        var ahora = DateTime.UtcNow;
        var zona = new TaxonomiaZona
        {
            EmpresaId = empresaId,
            Nombre = nombre,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        db.Set<TaxonomiaZona>().Add(zona);
        await db.SaveChangesAsync(ct);
        return MapZona(zona, []);
    }

    public async Task<TaxonomiaZonaDto> EditarZonaAsync(
        Guid zonaId, EditarTaxonomiaZonaRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var zona = await FindZonaAsync(zonaId, empresaId, tracking: true, ct);
        var nombre = NormalizarNombre(request.Nombre, "el nombre de la zona de taxonomía");

        if (await ExisteZonaConNombreAsync(empresaId, nombre, excluirId: zonaId, ct))
            throw AlmacenException.TaxonomiaZonaDuplicada(nombre);

        zona.Nombre = nombre;
        zona.Activo = request.Activo;
        zona.ActualizadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        var puntos = await db.Set<TaxonomiaZonaPunto>()
            .AsNoTracking()
            .Where(zp => zp.TaxonomiaZonaId == zonaId)
            .Select(zp => zp.TaxonomiaPunto)
            .OrderBy(p => p.Codigo)
            .ToListAsync(ct);
        return MapZona(zona, puntos.Select(MapPunto).ToList());
    }

    public async Task<TaxonomiaPuntoDto> CrearPuntoAsync(
        CrearTaxonomiaPuntoRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var (codigo, nombre) = NormalizarPunto(request.Codigo, request.Nombre);

        if (await db.Set<TaxonomiaPunto>()
                .AnyAsync(p => p.EmpresaId == empresaId && p.Codigo == codigo, ct))
            throw AlmacenException.TaxonomiaPuntoDuplicado(codigo);

        var ahora = DateTime.UtcNow;
        var punto = new TaxonomiaPunto
        {
            EmpresaId = empresaId,
            Codigo = codigo,
            Nombre = nombre,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        db.Set<TaxonomiaPunto>().Add(punto);
        await db.SaveChangesAsync(ct);
        return MapPunto(punto);
    }

    public async Task<TaxonomiaPuntoDto> EditarPuntoAsync(
        Guid puntoId, EditarTaxonomiaPuntoRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var punto = await FindPuntoAsync(puntoId, empresaId, tracking: true, ct);
        var (codigo, nombre) = NormalizarPunto(request.Codigo, request.Nombre);

        if (await db.Set<TaxonomiaPunto>()
                .AnyAsync(p => p.EmpresaId == empresaId && p.Codigo == codigo && p.Id != puntoId, ct))
            throw AlmacenException.TaxonomiaPuntoDuplicado(codigo);

        punto.Codigo = codigo;
        punto.Nombre = nombre;
        punto.Activo = request.Activo;
        punto.ActualizadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return MapPunto(punto);
    }

    public async Task AsignarPuntoAZonaAsync(
        Guid zonaId, Guid puntoId, Guid empresaId, CancellationToken ct = default)
    {
        await FindZonaAsync(zonaId, empresaId, tracking: false, ct);
        await FindPuntoAsync(puntoId, empresaId, tracking: false, ct);

        var yaExiste = await db.Set<TaxonomiaZonaPunto>()
            .AnyAsync(zp => zp.TaxonomiaZonaId == zonaId && zp.TaxonomiaPuntoId == puntoId, ct);
        if (yaExiste) return; // idempotente

        db.Set<TaxonomiaZonaPunto>().Add(new TaxonomiaZonaPunto
        {
            TaxonomiaZonaId = zonaId,
            TaxonomiaPuntoId = puntoId,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task QuitarPuntoDeZonaAsync(
        Guid zonaId, Guid puntoId, Guid empresaId, CancellationToken ct = default)
    {
        await FindZonaAsync(zonaId, empresaId, tracking: false, ct);
        await FindPuntoAsync(puntoId, empresaId, tracking: false, ct);

        var asignacion = await db.Set<TaxonomiaZonaPunto>()
                .FirstOrDefaultAsync(
                    zp => zp.TaxonomiaZonaId == zonaId && zp.TaxonomiaPuntoId == puntoId, ct)
            ?? throw AlmacenException.NoEncontrado("La asignación zona-punto no existe en tu empresa.");

        var enUso = await db.Set<Ubicacion>()
            .AnyAsync(u =>
                u.TaxonomiaPuntoId == puntoId &&
                u.Zona.TaxonomiaZonaId == zonaId &&
                u.Zona.Almacen.EmpresaId == empresaId, ct);
        if (enUso)
            throw AlmacenException.TaxonomiaPuntoEnUso();

        db.Set<TaxonomiaZonaPunto>().Remove(asignacion);
        await db.SaveChangesAsync(ct);
    }

    private async Task<TaxonomiaZona> FindZonaAsync(
        Guid zonaId, Guid empresaId, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? db.Set<TaxonomiaZona>()
            : db.Set<TaxonomiaZona>().AsNoTracking();
        return await query.FirstOrDefaultAsync(
                z => z.Id == zonaId && z.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado(
                "Zona de taxonomía no encontrada en tu empresa.");
    }

    private async Task<TaxonomiaPunto> FindPuntoAsync(
        Guid puntoId, Guid empresaId, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? db.Set<TaxonomiaPunto>()
            : db.Set<TaxonomiaPunto>().AsNoTracking();
        return await query.FirstOrDefaultAsync(
                p => p.Id == puntoId && p.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado(
                "Punto de taxonomía no encontrado en tu empresa.");
    }

    private Task<bool> ExisteZonaConNombreAsync(
        Guid empresaId, string nombre, Guid? excluirId, CancellationToken ct)
    {
        var buscado = nombre.ToLowerInvariant();
        return db.Set<TaxonomiaZona>().AnyAsync(z =>
            z.EmpresaId == empresaId &&
            z.Nombre.ToLower() == buscado &&
            (excluirId == null || z.Id != excluirId), ct);
    }

    private static string NormalizarNombre(string? valor, string campo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio))
            throw AlmacenException.DatosInvalidos($"Falta {campo}.");
        if (limpio.Length > 200)
            throw AlmacenException.DatosInvalidos($"El campo {campo} supera 200 caracteres.");
        return limpio;
    }

    private static (string Codigo, string? Nombre) NormalizarPunto(string? codigo, string? nombre)
    {
        var codigoLimpio = codigo?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(codigoLimpio))
            throw AlmacenException.DatosInvalidos("Falta el código del punto de taxonomía.");
        if (codigoLimpio.Length > 30)
            throw AlmacenException.DatosInvalidos("El código del punto de taxonomía supera 30 caracteres.");

        var nombreLimpio = nombre?.Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio)) nombreLimpio = null;
        else if (nombreLimpio.Length > 200)
            throw AlmacenException.DatosInvalidos("El nombre del punto de taxonomía supera 200 caracteres.");

        return (codigoLimpio, nombreLimpio);
    }

    private static TaxonomiaZonaDto MapZona(
        TaxonomiaZona z, IReadOnlyList<TaxonomiaPuntoDto> puntos) => new(
        z.Id, z.Nombre, z.Activo, z.CreadoEn, z.ActualizadoEn, puntos);

    private static TaxonomiaPuntoDto MapPunto(TaxonomiaPunto p) => new(
        p.Id, p.Codigo, p.Nombre, p.Activo, p.CreadoEn, p.ActualizadoEn);
}
