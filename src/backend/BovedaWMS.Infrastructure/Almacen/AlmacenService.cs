using BovedaWMS.Application.Almacen;
using BovedaWMS.Application.Common;
using BovedaWMS.Domain.Almacen;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Almacen;

/// <summary>
/// Estructura física por empresa (spec-002). Siempre acotado a la empresa
/// del token (R-12); id de otra empresa → 404 sin revelar existencia.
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

    public async Task<EstructuraDto> ObtenerEstructuraAsync(Guid empresaId, CancellationToken ct = default)
    {
        var empresa = await ObtenerEmpresaActualAsync(empresaId, ct);

        var almacenes = await db.Set<Domain.Almacen.Almacen>()
            .AsNoTracking()
            .Where(a => a.EmpresaId == empresaId)
            .OrderBy(a => a.Nombre)
            .Include(a => a.Zonas.OrderBy(z => z.Nombre))
                .ThenInclude(z => z.Ubicaciones.OrderBy(u => u.Codigo))
            .ToListAsync(ct);

        return new EstructuraDto(empresa, almacenes.Select(a => new AlmacenArbolDto(
            a.Id, a.Codigo, a.Nombre, a.Direccion, a.Activo,
            a.Zonas.Select(z => new ZonaArbolDto(
                z.Id, z.Nombre, z.Activo,
                z.Ubicaciones.Select(MapUbicacion).ToList())).ToList())).ToList());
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

        if (await db.Set<Domain.Almacen.Almacen>()
                .AnyAsync(a => a.EmpresaId == empresaId && a.Codigo == codigo, ct))
            throw AlmacenException.CodigoAlmacenDuplicado(codigo);

        var ahora = DateTime.UtcNow;
        var almacen = new Domain.Almacen.Almacen
        {
            EmpresaId = empresaId,
            Codigo = codigo,
            Nombre = nombre,
            Direccion = NormalizarOpcional(request.Direccion),
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };

        // Siembra transaccional (CA-01): zona «General» + ubicación «GENERAL»
        // en el mismo SaveChanges, sin pasos extra para el Administrador.
        var zonaGeneral = new Zona
        {
            Almacen = almacen,
            Nombre = "General",
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        zonaGeneral.Ubicaciones.Add(new Ubicacion
        {
            Codigo = "GENERAL",
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        });
        almacen.Zonas.Add(zonaGeneral);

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
        almacen.Direccion = NormalizarOpcional(request.Direccion);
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
            .OrderBy(z => z.Nombre)
            .ToListAsync(ct);
        return zonas.Select(MapZona).ToList();
    }

    public async Task<ZonaDto> CrearZonaAsync(
        Guid almacenId, CrearZonaRequest request, Guid empresaId, CancellationToken ct = default)
    {
        await FindAlmacenAsync(almacenId, empresaId, tracking: false, ct);
        var nombre = NormalizarNombre(request.Nombre, "el nombre de la zona");

        if (await ExisteZonaConNombreAsync(almacenId, nombre, excluirId: null, ct))
            throw AlmacenException.NombreZonaDuplicado(nombre);

        var ahora = DateTime.UtcNow;
        var zona = new Zona
        {
            AlmacenId = almacenId,
            Nombre = nombre,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        db.Set<Zona>().Add(zona);
        await db.SaveChangesAsync(ct);
        return MapZona(zona);
    }

    public async Task<ZonaDto> EditarZonaAsync(
        Guid zonaId, EditarZonaRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var zona = await FindZonaAsync(zonaId, empresaId, ct);
        var nombre = NormalizarNombre(request.Nombre, "el nombre de la zona");

        if (await ExisteZonaConNombreAsync(zona.AlmacenId, nombre, excluirId: zonaId, ct))
            throw AlmacenException.NombreZonaDuplicado(nombre);

        zona.Nombre = nombre;
        zona.Activo = request.Activo;
        zona.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapZona(zona);
    }

    public async Task<IReadOnlyList<UbicacionDto>> ListarUbicacionesAsync(
        Guid zonaId, Guid empresaId, CancellationToken ct = default)
    {
        await FindZonaAsync(zonaId, empresaId, ct, tracking: false);
        var ubicaciones = await db.Set<Ubicacion>()
            .AsNoTracking()
            .Where(u => u.ZonaId == zonaId)
            .OrderBy(u => u.Codigo)
            .ToListAsync(ct);
        return ubicaciones.Select(MapUbicacion).ToList();
    }

    public async Task<UbicacionDto> CrearUbicacionAsync(
        Guid zonaId, CrearUbicacionRequest request, Guid empresaId, CancellationToken ct = default)
    {
        await FindZonaAsync(zonaId, empresaId, ct, tracking: false);
        var codigo = NormalizarCodigo(request.Codigo, "el código de la ubicación");

        if (await db.Set<Ubicacion>()
                .AnyAsync(u => u.ZonaId == zonaId && u.Codigo == codigo, ct))
            throw AlmacenException.CodigoUbicacionDuplicado(codigo);

        var ahora = DateTime.UtcNow;
        var ubicacion = new Ubicacion
        {
            ZonaId = zonaId,
            Codigo = codigo,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };
        db.Set<Ubicacion>().Add(ubicacion);
        await db.SaveChangesAsync(ct);
        return MapUbicacion(ubicacion);
    }

    public async Task<UbicacionDto> EditarUbicacionAsync(
        Guid ubicacionId, EditarUbicacionRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var ubicacion = await FindUbicacionAsync(ubicacionId, empresaId, ct);
        var codigo = NormalizarCodigo(request.Codigo, "el código de la ubicación");

        if (await db.Set<Ubicacion>()
                .AnyAsync(u => u.ZonaId == ubicacion.ZonaId && u.Codigo == codigo && u.Id != ubicacionId, ct))
            throw AlmacenException.CodigoUbicacionDuplicado(codigo);

        ubicacion.Codigo = codigo;
        ubicacion.Activo = request.Activo;
        ubicacion.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapUbicacion(ubicacion);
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
        var query = tracking ? db.Set<Zona>() : db.Set<Zona>().AsNoTracking();
        return await query.FirstOrDefaultAsync(
                z => z.Id == zonaId && z.Almacen.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Zona no encontrada en tu empresa.");
    }

    private async Task<Ubicacion> FindUbicacionAsync(Guid ubicacionId, Guid empresaId, CancellationToken ct)
    {
        return await db.Set<Ubicacion>()
                .FirstOrDefaultAsync(
                    u => u.Id == ubicacionId && u.Zona.Almacen.EmpresaId == empresaId, ct)
            ?? throw AlmacenException.NoEncontrado("Ubicación no encontrada en tu empresa.");
    }

    private async Task<bool> ExisteZonaConNombreAsync(
        Guid almacenId, string nombre, Guid? excluirId, CancellationToken ct)
    {
        var buscado = nombre.ToLowerInvariant();
        return await db.Set<Zona>()
            .AnyAsync(z => z.AlmacenId == almacenId &&
                z.Nombre.ToLower() == buscado &&
                (excluirId == null || z.Id != excluirId), ct);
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

    private static string? NormalizarOpcional(string? valor)
    {
        var limpio = valor?.Trim();
        return string.IsNullOrWhiteSpace(limpio) ? null : limpio;
    }

    private static EmpresaDto MapEmpresa(Empresa empresa) => new(empresa.Id, empresa.Nombre, empresa.Activo);

    private static AlmacenDto MapAlmacen(Domain.Almacen.Almacen a) => new(
        a.Id, a.EmpresaId, a.Codigo, a.Nombre, a.Direccion, a.Activo, a.CreadoEn, a.ActualizadoEn);

    private static ZonaDto MapZona(Zona z) => new(
        z.Id, z.AlmacenId, z.Nombre, z.Activo, z.CreadoEn, z.ActualizadoEn);

    private static UbicacionDto MapUbicacion(Ubicacion u) => new(
        u.Id, u.ZonaId, u.Codigo, u.Activo, u.CreadoEn, u.ActualizadoEn);
}
