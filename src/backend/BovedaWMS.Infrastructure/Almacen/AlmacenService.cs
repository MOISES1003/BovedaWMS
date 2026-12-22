using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Common;
using BovedaWMS.Application.Identidad;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Almacen;

/// <summary>
/// Estructura física por empresa (spec-002). Siempre acotado a la empresa
/// del token (R-12); id de otra empresa → 404 sin revelar existencia.
/// Enmienda 2026-12-22: zonas y puntos físicos referencian la taxonomía.
/// </summary>
public class AlmacenService(BovedaWMSDbContext db, IReferenciasAlmacen referencias) : IAlmacenService
{
    public async Task<EmpresaDto> ObtenerEmpresaActualAsync(Guid empresaId, CancellationToken ct = default)
    {
        var empresa = await db.Set<Empresa>()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Empresa no encontrada.");
        return MapEmpresa(empresa);
    }

    public async Task<EmpresaDto> ConfigurarSesionAsync(
        Guid empresaId, ConfigurarSesionRequest request, CancellationToken ct = default)
    {
        if (request.MinutosInactividadSesion < SesionReglas.MinutosInactividadMinimo ||
            request.MinutosInactividadSesion > SesionReglas.MinutosInactividadMaximo)
        {
            throw new AlmacenException(
                "SESION_MINUTOS_INVALIDOS",
                $"El tiempo de inactividad debe estar entre {SesionReglas.MinutosInactividadMinimo} y {SesionReglas.MinutosInactividadMaximo} minutos.",
                400);
        }

        var empresa = await db.Set<Empresa>()
            .FirstOrDefaultAsync(e => e.Id == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Empresa no encontrada.");

        empresa.MinutosInactividadSesion = request.MinutosInactividadSesion;
        empresa.ActualizadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return MapEmpresa(empresa);
    }

    public async Task<EstructuraDto> ObtenerEstructuraAsync(Guid empresaId, CancellationToken ct = default)
    {
        var empresa = await ObtenerEmpresaActualAsync(empresaId, ct);

        var almacenes = await db.Set<Domain.Almacen.Almacen>()
            .AsNoTracking()
            .Where(a => a.EmpresaId == empresaId)
            .Include(a => a.Zonas)
                .ThenInclude(z => z.TaxonomiaZona)
            .Include(a => a.Zonas)
                .ThenInclude(z => z.Ubicaciones)
                    .ThenInclude(u => u.TaxonomiaPunto)
            .ToListAsync(ct);

        return new EstructuraDto(empresa, almacenes
            .OrderBy(a => a.Nombre)
            .Select(a => new AlmacenArbolDto(
                a.Id, a.Codigo, a.Nombre, a.Direccion, a.Activo,
                a.Zonas
                    .OrderBy(z => z.TaxonomiaZona.Nombre)
                    .Select(z => new ZonaArbolDto(
                        z.Id, z.TaxonomiaZonaId, z.TaxonomiaZona.Nombre, z.Activo,
                        z.Ubicaciones
                            .OrderBy(u => u.TaxonomiaPunto.Codigo)
                            .Select(MapUbicacion)
                            .ToList()))
                    .ToList()))
            .ToList());
    }

    public async Task<PagedResult<AlmacenDto>> ListarAlmacenesAsync(
        Guid empresaId, string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Set<Domain.Almacen.Almacen>()
            .AsNoTracking()
            .Where(a => a.EmpresaId == empresaId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a =>
                a.Nombre.ToLower().Contains(term) ||
                a.Codigo.ToLower().Contains(term));
        }

        var total = await query.CountAsync(ct);
        var almacenes = await query
            .OrderBy(a => a.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<AlmacenDto>(almacenes.Select(MapAlmacen).ToList(), total, page, pageSize);
    }

    public async Task<AlmacenDto> ObtenerAlmacenAsync(Guid almacenId, Guid empresaId, CancellationToken ct = default)
    {
        var almacen = await FindAlmacenAsync(almacenId, empresaId, tracking: false, ct);
        return MapAlmacen(almacen);
    }

    public async Task<AlmacenDto> CrearAlmacenAsync(CrearAlmacenRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var codigo = NormalizarCodigo(request.Codigo, "el código del almacén");
        var nombre = NormalizarNombre(request.Nombre, "el nombre del almacén");
        var direccion = NormalizarDireccion(request.Direccion);

        if (await db.Set<Domain.Almacen.Almacen>()
                .AnyAsync(a => a.EmpresaId == empresaId && a.Codigo == codigo, ct))
            throw AlmacenException.CodigoAlmacenDuplicado(codigo);

        var ahora = DateTime.UtcNow;
        var almacen = new Domain.Almacen.Almacen
        {
            EmpresaId = empresaId,
            Codigo = codigo,
            Nombre = nombre,
            Direccion = direccion,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };

        // Sin siembra automática de zonas/puntos (enmienda spec-002 2026-12-21):
        // el Administrador crea las zonas/áreas y puntos de almacenaje que necesite.
        db.Set<Domain.Almacen.Almacen>().Add(almacen);
        await db.SaveChangesAsync(ct);
        return MapAlmacen(almacen);
    }

    public async Task<AlmacenDto> EditarAlmacenAsync(
        Guid almacenId, EditarAlmacenRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var almacen = await FindAlmacenAsync(almacenId, empresaId, tracking: true, ct);
        var codigo = NormalizarCodigo(request.Codigo, "el código del almacén");
        var nombre = NormalizarNombre(request.Nombre, "el nombre del almacén");
        var direccion = NormalizarDireccion(request.Direccion);

        if (await db.Set<Domain.Almacen.Almacen>()
                .AnyAsync(a => a.EmpresaId == empresaId && a.Codigo == codigo && a.Id != almacenId, ct))
            throw AlmacenException.CodigoAlmacenDuplicado(codigo);

        // CA-03: no desactivar un almacén con pedidos abiertos (guarda
        // conectada a Pedidos en la spec-004 vía IReferenciasAlmacen).
        if (almacen.Activo && !request.Activo &&
            await referencias.TienePedidosAbiertosAsync(almacenId, ct))
            throw AlmacenException.AlmacenConPedidosAbiertos(almacen.Codigo);

        almacen.Codigo = codigo;
        almacen.Nombre = nombre;
        almacen.Direccion = direccion;
        almacen.Activo = request.Activo;
        almacen.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapAlmacen(almacen);
    }

    public async Task<IReadOnlyList<ZonaDto>> ListarZonasAsync(
        Guid almacenId, Guid empresaId, CancellationToken ct = default)
    {
        await FindAlmacenAsync(almacenId, empresaId, tracking: false, ct);
        var zonas = await db.Set<Zona>()
            .AsNoTracking()
            .Where(z => z.AlmacenId == almacenId)
            .Include(z => z.TaxonomiaZona)
            .ToListAsync(ct);
        return zonas
            .OrderBy(z => z.TaxonomiaZona.Nombre)
            .Select(z => MapZona(z, z.TaxonomiaZona.Nombre))
            .ToList();
    }

    public async Task<ZonaDto> CrearZonaAsync(
        Guid almacenId, CrearZonaRequest request, Guid empresaId, CancellationToken ct = default)
    {
        await FindAlmacenAsync(almacenId, empresaId, tracking: false, ct);
        var taxonomia = await ResolverTaxonomiaZonaAsync(
            request.TaxonomiaZonaId, empresaId, permitirInactiva: false, ct);

        if (await db.Set<Zona>().AnyAsync(
                z => z.AlmacenId == almacenId && z.TaxonomiaZonaId == taxonomia.Id, ct))
            throw AlmacenException.ZonaTaxonomiaDuplicada();

        var ahora = DateTime.UtcNow;
        var zona = new Zona
        {
            AlmacenId = almacenId,
            TaxonomiaZonaId = taxonomia.Id,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        db.Set<Zona>().Add(zona);
        await db.SaveChangesAsync(ct);
        return MapZona(zona, taxonomia.Nombre);
    }

    public async Task<ZonaDto> EditarZonaAsync(
        Guid zonaId, EditarZonaRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var zona = await FindZonaAsync(zonaId, empresaId, ct);
        var mismaZona = zona.TaxonomiaZonaId == request.TaxonomiaZonaId;
        var taxonomia = await ResolverTaxonomiaZonaAsync(
            request.TaxonomiaZonaId, empresaId, permitirInactiva: mismaZona, ct);

        if (await db.Set<Zona>().AnyAsync(
                z => z.AlmacenId == zona.AlmacenId &&
                     z.TaxonomiaZonaId == taxonomia.Id &&
                     z.Id != zonaId, ct))
            throw AlmacenException.ZonaTaxonomiaDuplicada();

        zona.TaxonomiaZonaId = taxonomia.Id;
        zona.Activo = request.Activo;
        zona.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapZona(zona, taxonomia.Nombre);
    }

    public async Task<IReadOnlyList<UbicacionDto>> ListarUbicacionesAsync(
        Guid zonaId, Guid empresaId, CancellationToken ct = default)
    {
        await FindZonaAsync(zonaId, empresaId, ct, tracking: false);
        var ubicaciones = await db.Set<Ubicacion>()
            .AsNoTracking()
            .Where(u => u.ZonaId == zonaId)
            .Include(u => u.TaxonomiaPunto)
            .ToListAsync(ct);
        return ubicaciones
            .OrderBy(u => u.TaxonomiaPunto.Codigo)
            .Select(MapUbicacion)
            .ToList();
    }

    public async Task<UbicacionDto> CrearUbicacionAsync(
        Guid zonaId, CrearUbicacionRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var zona = await FindZonaAsync(zonaId, empresaId, ct, tracking: false);
        var punto = await ResolverTaxonomiaPuntoAsync(
            request.TaxonomiaPuntoId, empresaId, permitirInactivo: false, ct);
        await ValidarPuntoAsignadoAZonaAsync(zona, punto.Id, ct);

        if (await db.Set<Ubicacion>().AnyAsync(
                u => u.ZonaId == zonaId && u.TaxonomiaPuntoId == punto.Id, ct))
            throw AlmacenException.UbicacionTaxonomiaDuplicada();

        var ahora = DateTime.UtcNow;
        var ubicacion = new Ubicacion
        {
            ZonaId = zonaId,
            TaxonomiaPuntoId = punto.Id,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        db.Set<Ubicacion>().Add(ubicacion);
        await db.SaveChangesAsync(ct);
        return MapUbicacion(ubicacion, punto);
    }

    public async Task<UbicacionDto> EditarUbicacionAsync(
        Guid ubicacionId, EditarUbicacionRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var ubicacion = await db.Set<Ubicacion>()
            .Include(u => u.Zona)
                .ThenInclude(z => z.Almacen)
            .FirstOrDefaultAsync(
                u => u.Id == ubicacionId && u.Zona.Almacen.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Punto de almacenaje no encontrado en tu empresa.");

        var mismoPunto = ubicacion.TaxonomiaPuntoId == request.TaxonomiaPuntoId;
        var punto = await ResolverTaxonomiaPuntoAsync(
            request.TaxonomiaPuntoId, empresaId, permitirInactivo: mismoPunto, ct);
        await ValidarPuntoAsignadoAZonaAsync(ubicacion.Zona, punto.Id, ct);

        if (await db.Set<Ubicacion>().AnyAsync(
                u => u.ZonaId == ubicacion.ZonaId &&
                     u.TaxonomiaPuntoId == punto.Id &&
                     u.Id != ubicacionId, ct))
            throw AlmacenException.UbicacionTaxonomiaDuplicada();

        ubicacion.TaxonomiaPuntoId = punto.Id;
        ubicacion.Activo = request.Activo;
        ubicacion.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapUbicacion(ubicacion, punto);
    }

    private async Task<TaxonomiaZona> ResolverTaxonomiaZonaAsync(
        Guid taxonomiaZonaId, Guid empresaId, bool permitirInactiva, CancellationToken ct)
    {
        var zona = await db.Set<TaxonomiaZona>()
            .AsNoTracking()
            .FirstOrDefaultAsync(z => z.Id == taxonomiaZonaId, ct);
        if (zona is null || zona.EmpresaId != empresaId)
            throw AlmacenException.NoEncontrado("Zona de taxonomía no encontrada en tu empresa.");
        if (!zona.Activo && !permitirInactiva)
            throw AlmacenException.DatosInvalidos(
                $"La zona de taxonomía «{zona.Nombre}» está inactiva y no puede seleccionarse.");
        return zona;
    }

    private async Task<TaxonomiaPunto> ResolverTaxonomiaPuntoAsync(
        Guid taxonomiaPuntoId, Guid empresaId, bool permitirInactivo, CancellationToken ct)
    {
        var punto = await db.Set<TaxonomiaPunto>()
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == taxonomiaPuntoId, ct);
        if (punto is null || punto.EmpresaId != empresaId)
            throw AlmacenException.NoEncontrado("Punto de taxonomía no encontrado en tu empresa.");
        if (!punto.Activo && !permitirInactivo)
            throw AlmacenException.DatosInvalidos(
                $"El punto de taxonomía «{punto.Codigo}» está inactivo y no puede seleccionarse.");
        return punto;
    }

    private async Task ValidarPuntoAsignadoAZonaAsync(
        Zona zonaFisica, Guid taxonomiaPuntoId, CancellationToken ct)
    {
        var asignado = await db.Set<TaxonomiaZonaPunto>().AnyAsync(
            zp => zp.TaxonomiaZonaId == zonaFisica.TaxonomiaZonaId &&
                  zp.TaxonomiaPuntoId == taxonomiaPuntoId, ct);
        if (!asignado)
            throw AlmacenException.UbicacionPuntoFueraDeZona();
    }

    private async Task<Domain.Almacen.Almacen> FindAlmacenAsync(
        Guid almacenId, Guid empresaId, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? db.Set<Domain.Almacen.Almacen>()
            : db.Set<Domain.Almacen.Almacen>().AsNoTracking();
        return await query.FirstOrDefaultAsync(a => a.Id == almacenId && a.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Almacén no encontrado en tu empresa.");
    }

    private async Task<Zona> FindZonaAsync(
        Guid zonaId, Guid empresaId, CancellationToken ct, bool tracking = true)
    {
        var query = tracking
            ? db.Set<Zona>().Include(z => z.Almacen).Include(z => z.TaxonomiaZona)
            : db.Set<Zona>().AsNoTracking().Include(z => z.Almacen).Include(z => z.TaxonomiaZona);
        return await query.FirstOrDefaultAsync(
                z => z.Id == zonaId && z.Almacen.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Zona / área no encontrada en tu empresa.");
    }

    private static string NormalizarCodigo(string? valor, string campo)
    {
        var limpio = valor?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(limpio))
            throw AlmacenException.DatosInvalidos($"Falta {campo}.");
        return limpio;
    }

    private static string NormalizarNombre(string? valor, string campo)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio))
            throw AlmacenException.DatosInvalidos($"Falta {campo}.");
        return limpio;
    }

    private static string NormalizarDireccion(string? valor)
    {
        var limpio = valor?.Trim();
        if (string.IsNullOrWhiteSpace(limpio))
            throw AlmacenException.DatosInvalidos("Falta la dirección del almacén.");
        if (limpio.Length > 300)
            throw AlmacenException.DatosInvalidos("La dirección del almacén supera 300 caracteres.");
        return limpio;
    }

    private static EmpresaDto MapEmpresa(Empresa empresa) => new(
        empresa.Id, empresa.Nombre, empresa.Ruc, empresa.Direccion,
        empresa.Telefono, empresa.Email, empresa.Activo, empresa.MinutosInactividadSesion);

    private static AlmacenDto MapAlmacen(Domain.Almacen.Almacen a) => new(
        a.Id, a.EmpresaId, a.Codigo, a.Nombre, a.Direccion, a.Activo, a.CreadoEn, a.ActualizadoEn);

    private static ZonaDto MapZona(Zona z, string nombreTaxonomia) => new(
        z.Id, z.AlmacenId, z.TaxonomiaZonaId, nombreTaxonomia, z.Activo, z.CreadoEn, z.ActualizadoEn);

    private static UbicacionDto MapUbicacion(Ubicacion u) =>
        MapUbicacion(u, u.TaxonomiaPunto);

    private static UbicacionDto MapUbicacion(Ubicacion u, TaxonomiaPunto punto) => new(
        u.Id, u.ZonaId, u.TaxonomiaPuntoId, punto.Codigo, punto.Nombre,
        u.Activo, u.CreadoEn, u.ActualizadoEn);
}
