using BovedaWMS.Application.Catalogo;
using BovedaWMS.Application.Common;
using BovedaWMS.Domain.Catalogo;
using BovedaWMS.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace BovedaWMS.Infrastructure.Catalogo;

/// <summary>
/// Catálogo por empresa (spec-003). Siempre acotado a la empresa del token
/// (R-12); un id de otra empresa responde 404 sin revelar existencia.
/// Enmienda 2026-12-22 (ADR-0009): el producto referencia una unidad maestra
/// configurada y activa en su empresa.
/// </summary>
public class CatalogoService(BovedaWMSDbContext db) : ICatalogoService
{
    private const int LimiteBusquedaPorDefecto = 20;
    private const int LimiteBusquedaMaximo = 50;

    public async Task<PagedResult<ProductoDto>> ListarProductosAsync(
        Guid empresaId, string? search, bool? activo, int page, int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Set<Producto>()
            .AsNoTracking()
            .Include(p => p.UnidadMedida)
            .Where(p => p.EmpresaId == empresaId);

        if (activo is { } filtroActivo)
            query = query.Where(p => p.Activo == filtroActivo);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Nombre.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term) ||
                (p.CodigoBarras != null && p.CodigoBarras.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(ct);
        var productos = await query
            .OrderBy(p => p.Nombre)
            .ThenBy(p => p.Sku)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var configs = await CargarConfiguracionesAsync(
            empresaId, productos.Select(p => p.UnidadMedidaId), ct);

        return new PagedResult<ProductoDto>(
            productos.Select(p => MapProducto(p, configs[p.UnidadMedidaId])).ToList(),
            total, page, pageSize);
    }

    public async Task<ProductoDto> ObtenerProductoAsync(
        Guid productoId, Guid empresaId, CancellationToken ct = default)
    {
        var producto = await FindProductoAsync(productoId, empresaId, tracking: false, ct);
        var config = await FindConfiguracionAsync(empresaId, producto.UnidadMedidaId, ct);
        return MapProducto(producto, config);
    }

    public async Task<ProductoDto> CrearProductoAsync(
        CrearProductoRequest request, Guid empresaId, CancellationToken ct = default)
    {
        var (sku, nombre, descripcion, codigoBarras) = NormalizarProducto(request);

        if (await db.Set<Producto>()
                .AnyAsync(p => p.EmpresaId == empresaId && p.Sku == sku, ct))
            throw CatalogoException.SkuDuplicado(sku);

        var config = await ResolverUnidadEmpresaAsync(
            request.UnidadMedidaId, empresaId, permitirInactiva: false, ct);

        var ahora = DateTime.UtcNow;
        var producto = new Producto
        {
            EmpresaId = empresaId,
            Sku = sku,
            Nombre = nombre,
            Descripcion = descripcion,
            UnidadMedidaId = config.UnidadMedidaId,
            CodigoBarras = codigoBarras,
            RequiereLote = request.RequiereLote,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };

        db.Set<Producto>().Add(producto);
        await db.SaveChangesAsync(ct);
        return MapProducto(producto, config);
    }

    public async Task<ProductoDto> EditarProductoAsync(
        Guid productoId, EditarProductoRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var producto = await FindProductoAsync(productoId, empresaId, tracking: true, ct);
        var (sku, nombre, descripcion, codigoBarras) = NormalizarProducto(
            request.Sku, request.Nombre, request.Descripcion, request.CodigoBarras);

        if (await db.Set<Producto>()
                .AnyAsync(p => p.EmpresaId == empresaId && p.Sku == sku && p.Id != productoId, ct))
            throw CatalogoException.SkuDuplicado(sku);

        var config = await ResolverUnidadEmpresaAsync(
            request.UnidadMedidaId, empresaId,
            permitirInactiva: request.UnidadMedidaId == producto.UnidadMedidaId, ct);

        producto.Sku = sku;
        producto.Nombre = nombre;
        producto.Descripcion = descripcion;
        producto.UnidadMedidaId = config.UnidadMedidaId;
        producto.CodigoBarras = codigoBarras;
        producto.RequiereLote = request.RequiereLote;
        producto.Activo = request.Activo;
        producto.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapProducto(producto, config);
    }

    public async Task<IReadOnlyList<ProductoDto>> BuscarProductosAsync(
        Guid empresaId, string? q, int limite = LimiteBusquedaPorDefecto,
        CancellationToken ct = default)
    {
        limite = Math.Clamp(limite, 1, LimiteBusquedaMaximo);

        // Solo activos: los desactivados no aparecen en selects de formularios (CA-04).
        var query = db.Set<Producto>()
            .AsNoTracking()
            .Include(p => p.UnidadMedida)
            .Where(p => p.EmpresaId == empresaId && p.Activo);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p =>
                p.Nombre.ToLower().Contains(term) ||
                p.Sku.ToLower().Contains(term) ||
                (p.CodigoBarras != null && p.CodigoBarras.ToLower().Contains(term)));
        }

        var productos = await query
            .OrderBy(p => p.Nombre)
            .ThenBy(p => p.Sku)
            .Take(limite)
            .ToListAsync(ct);

        var configs = await CargarConfiguracionesAsync(
            empresaId, productos.Select(p => p.UnidadMedidaId), ct);

        return productos.Select(p => MapProducto(p, configs[p.UnidadMedidaId])).ToList();
    }

    public async Task<IReadOnlyList<LoteDto>> ListarLotesAsync(
        Guid productoId, Guid empresaId, CancellationToken ct = default)
    {
        await FindProductoAsync(productoId, empresaId, tracking: false, ct);
        var lotes = await db.Set<Lote>()
            .AsNoTracking()
            .Where(l => l.ProductoId == productoId && l.EmpresaId == empresaId)
            .OrderBy(l => l.Codigo)
            .ToListAsync(ct);
        return lotes.Select(MapLote).ToList();
    }

    public async Task<LoteDto> CrearLoteAsync(
        Guid productoId, CrearLoteRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        await FindProductoAsync(productoId, empresaId, tracking: false, ct);
        var (codigo, fechaElaboracion, fechaVencimiento) = NormalizarLote(
            request.Codigo, request.FechaElaboracion, request.FechaVencimiento);

        if (await ExisteLoteConCodigoAsync(empresaId, productoId, codigo, excluirId: null, ct))
            throw CatalogoException.LoteCodigoDuplicado(codigo);

        var ahora = DateTime.UtcNow;
        var lote = new Lote
        {
            EmpresaId = empresaId,
            ProductoId = productoId,
            Codigo = codigo,
            FechaElaboracion = fechaElaboracion,
            FechaVencimiento = fechaVencimiento,
            Activo = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora,
        };

        db.Set<Lote>().Add(lote);
        await db.SaveChangesAsync(ct);
        return MapLote(lote);
    }

    public async Task<LoteDto> EditarLoteAsync(
        Guid loteId, EditarLoteRequest request, Guid empresaId,
        CancellationToken ct = default)
    {
        var lote = await db.Set<Lote>()
                .FirstOrDefaultAsync(l => l.Id == loteId && l.EmpresaId == empresaId, ct)
            ?? throw CatalogoException.NoEncontrado("Lote no encontrado en tu empresa.");

        var (codigo, fechaElaboracion, fechaVencimiento) = NormalizarLote(
            request.Codigo, request.FechaElaboracion, request.FechaVencimiento);

        if (await ExisteLoteConCodigoAsync(
                empresaId, lote.ProductoId, codigo, excluirId: loteId, ct))
            throw CatalogoException.LoteCodigoDuplicado(codigo);

        lote.Codigo = codigo;
        lote.FechaElaboracion = fechaElaboracion;
        lote.FechaVencimiento = fechaVencimiento;
        lote.Activo = request.Activo;
        lote.ActualizadoEn = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapLote(lote);
    }

    private async Task<Producto> FindProductoAsync(
        Guid productoId, Guid empresaId, bool tracking, CancellationToken ct)
    {
        var query = tracking
            ? db.Set<Producto>().Include(p => p.UnidadMedida)
            : db.Set<Producto>().AsNoTracking().Include(p => p.UnidadMedida);
        return await query.FirstOrDefaultAsync(
                p => p.Id == productoId && p.EmpresaId == empresaId, ct)
            ?? throw CatalogoException.NoEncontrado("Producto no encontrado en tu empresa.");
    }

    private async Task<EmpresaUnidadMedida> ResolverUnidadEmpresaAsync(
        Guid unidadMedidaId, Guid empresaId, bool permitirInactiva, CancellationToken ct)
    {
        var config = await db.Set<EmpresaUnidadMedida>()
            .AsNoTracking()
            .Include(e => e.UnidadMedida)
            .FirstOrDefaultAsync(
                e => e.EmpresaId == empresaId && e.UnidadMedidaId == unidadMedidaId, ct);
        if (config is null)
        {
            var existeMaestra = await db.Set<UnidadMedida>()
                .AnyAsync(u => u.Id == unidadMedidaId, ct);
            if (!existeMaestra)
                throw CatalogoException.NoEncontrado("Unidad de medida no encontrada.");
            throw CatalogoException.DatosInvalidos(
                "La unidad de medida seleccionada no está configurada en tu empresa.");
        }
        if (!config.Activo && !permitirInactiva)
            throw CatalogoException.DatosInvalidos(
                $"La unidad de medida «{config.UnidadMedida.Codigo}» está inactiva en tu empresa.");
        return config;
    }

    private async Task<EmpresaUnidadMedida> FindConfiguracionAsync(
        Guid empresaId, Guid unidadMedidaId, CancellationToken ct)
    {
        return await db.Set<EmpresaUnidadMedida>()
            .AsNoTracking()
            .Include(e => e.UnidadMedida)
            .FirstOrDefaultAsync(
                e => e.EmpresaId == empresaId && e.UnidadMedidaId == unidadMedidaId, ct)
            ?? throw CatalogoException.DatosInvalidos(
                "La unidad de medida del producto no está configurada en la empresa.");
    }

    private async Task<Dictionary<Guid, EmpresaUnidadMedida>> CargarConfiguracionesAsync(
        Guid empresaId, IEnumerable<Guid> unidadIds, CancellationToken ct)
    {
        var ids = unidadIds.Distinct().ToList();
        if (ids.Count == 0) return [];
        return await db.Set<EmpresaUnidadMedida>()
            .AsNoTracking()
            .Include(e => e.UnidadMedida)
            .Where(e => e.EmpresaId == empresaId && ids.Contains(e.UnidadMedidaId))
            .ToDictionaryAsync(e => e.UnidadMedidaId, ct);
    }

    private Task<bool> ExisteLoteConCodigoAsync(
        Guid empresaId, Guid productoId, string codigo, Guid? excluirId, CancellationToken ct) =>
        db.Set<Lote>().AnyAsync(l =>
            l.EmpresaId == empresaId &&
            l.ProductoId == productoId &&
            l.Codigo == codigo &&
            (excluirId == null || l.Id != excluirId), ct);

    private static (string Sku, string Nombre, string? Descripcion, string? CodigoBarras)
        NormalizarProducto(CrearProductoRequest request) =>
        NormalizarProducto(request.Sku, request.Nombre, request.Descripcion, request.CodigoBarras);

    private static (string Sku, string Nombre, string? Descripcion, string? CodigoBarras)
        NormalizarProducto(
            string? sku, string? nombre, string? descripcion, string? codigoBarras)
    {
        var skuLimpio = sku?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(skuLimpio))
            throw CatalogoException.DatosInvalidos("Falta el SKU del producto.");
        if (skuLimpio.Length > 50)
            throw CatalogoException.DatosInvalidos("El SKU supera 50 caracteres.");

        var nombreLimpio = nombre?.Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
            throw CatalogoException.DatosInvalidos("Falta el nombre del producto.");
        if (nombreLimpio.Length > 200)
            throw CatalogoException.DatosInvalidos("El nombre supera 200 caracteres.");

        var descripcionLimpia = descripcion?.Trim();
        if (string.IsNullOrWhiteSpace(descripcionLimpia)) descripcionLimpia = null;
        else if (descripcionLimpia.Length > 500)
            throw CatalogoException.DatosInvalidos("La descripción supera 500 caracteres.");

        var codigoLimpio = codigoBarras?.Trim();
        if (string.IsNullOrWhiteSpace(codigoLimpio)) codigoLimpio = null;
        else if (codigoLimpio.Length > 50)
            throw CatalogoException.DatosInvalidos("El código de barras supera 50 caracteres.");

        return (skuLimpio, nombreLimpio, descripcionLimpia, codigoLimpio);
    }

    private static (string Codigo, DateOnly? FechaElaboracion, DateOnly? FechaVencimiento)
        NormalizarLote(string? codigo, DateOnly? fechaElaboracion, DateOnly? fechaVencimiento)
    {
        var codigoLimpio = codigo?.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(codigoLimpio))
            throw CatalogoException.DatosInvalidos("Falta el código del lote.");
        if (codigoLimpio.Length > 50)
            throw CatalogoException.DatosInvalidos("El código del lote supera 50 caracteres.");

        if (fechaElaboracion is { } elaboracion && fechaVencimiento is { } vencimiento &&
            vencimiento < elaboracion)
        {
            throw CatalogoException.DatosInvalidos(
                "La fecha de vencimiento no puede ser anterior a la fecha de elaboración.");
        }

        return (codigoLimpio, fechaElaboracion, fechaVencimiento);
    }

    private static ProductoDto MapProducto(Producto p, EmpresaUnidadMedida config) => new(
        p.Id, p.EmpresaId, p.Sku, p.Nombre, p.Descripcion,
        p.UnidadMedidaId, config.UnidadMedida.Codigo, config.UnidadMedida.Nombre,
        config.Decimales, config.CantidadMinima, config.Incremento,
        p.CodigoBarras, p.RequiereLote, p.Activo, p.CreadoEn, p.ActualizadoEn);

    private static LoteDto MapLote(Lote l) => new(
        l.Id, l.EmpresaId, l.ProductoId, l.Codigo, l.FechaElaboracion,
        l.FechaVencimiento, l.Activo, l.CreadoEn, l.ActualizadoEn);
}
