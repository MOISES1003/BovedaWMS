using BovedaWMS.Application.Common;

namespace BovedaWMS.Application.Catalogo;

/// <summary>
/// Catálogo de productos y lotes de la empresa del actor (spec-003, módulo
/// Catálogo). Toda operación se acota a la empresa del token (R-12); un id de
/// otra empresa se comporta como no encontrado (404).
/// </summary>
public interface ICatalogoService
{
    Task<PagedResult<ProductoDto>> ListarProductosAsync(
        Guid empresaId, string? search, bool? activo, int page, int pageSize,
        CancellationToken ct = default);

    Task<ProductoDto> ObtenerProductoAsync(Guid productoId, Guid empresaId, CancellationToken ct = default);

    Task<ProductoDto> CrearProductoAsync(
        CrearProductoRequest request, Guid empresaId, CancellationToken ct = default);

    Task<ProductoDto> EditarProductoAsync(
        Guid productoId, EditarProductoRequest request, Guid empresaId, CancellationToken ct = default);

    /// <summary>Búsqueda rápida para formularios (Pedidos/Inventario): solo activos, top 20.</summary>
    Task<IReadOnlyList<ProductoDto>> BuscarProductosAsync(
        Guid empresaId, string? q, int limite = 20, CancellationToken ct = default);

    Task<IReadOnlyList<LoteDto>> ListarLotesAsync(
        Guid productoId, Guid empresaId, CancellationToken ct = default);

    Task<LoteDto> CrearLoteAsync(
        Guid productoId, CrearLoteRequest request, Guid empresaId, CancellationToken ct = default);

    Task<LoteDto> EditarLoteAsync(
        Guid loteId, EditarLoteRequest request, Guid empresaId, CancellationToken ct = default);
}

/// <summary>Unidades de medida maestras y configuración por empresa (ADR-0009).</summary>
public interface IUnidadesMedidaService
{
    /// <summary>Catálogo maestro global; disponible para el Administrador aun sin empresa (onboarding).</summary>
    Task<IReadOnlyList<UnidadMedidaMaestraDto>> ListarMaestrasAsync(CancellationToken ct = default);

    /// <summary>Solo las unidades configuradas por la empresa del token (lectura roles internos).</summary>
    Task<IReadOnlyList<UnidadMedidaEmpresaDto>> ListarEmpresaAsync(
        Guid empresaId, CancellationToken ct = default);

    /// <summary>Upsert de la configuración de la empresa para una unidad maestra (solo Administrador).</summary>
    Task<UnidadMedidaEmpresaDto> ConfigurarAsync(
        Guid unidadMedidaId, ConfigurarUnidadMedidaRequest request, Guid empresaId,
        CancellationToken ct = default);
}

/// <summary>Reglas de configuración de unidades compartidas por unidades y onboarding (ADR-0009).</summary>
public static class UnidadMedidaReglas
{
    public const int DecimalesMinimo = 0;
    public const int DecimalesMaximo = 3;

    /// <summary>Devuelve el motivo de invalidación o null si la configuración es válida.</summary>
    public static string? Validar(
        Domain.Catalogo.UnidadMedida unidad, int decimales, decimal cantidadMinima, decimal incremento)
    {
        if (decimales < DecimalesMinimo || decimales > DecimalesMaximo)
            return "Los decimales deben estar entre 0 y 3.";
        if (!unidad.AdmiteDecimales && decimales != 0)
            return $"La unidad «{unidad.Codigo}» es entera y no admite decimales.";
        if (cantidadMinima <= 0)
            return "La cantidad mínima debe ser mayor que cero.";
        if (incremento <= 0)
            return "El incremento debe ser mayor que cero.";
        if (TieneMasDecimales(cantidadMinima, decimales))
            return $"La cantidad mínima no puede tener más de {decimales} decimales para la unidad «{unidad.Codigo}».";
        if (TieneMasDecimales(incremento, decimales))
            return $"El incremento no puede tener más de {decimales} decimales para la unidad «{unidad.Codigo}».";
        return null;
    }

    public static bool TieneMasDecimales(decimal valor, int decimales)
    {
        if (decimales < 0) decimales = 0;
        if (decimales > DecimalesMaximo) decimales = DecimalesMaximo;
        return valor != decimal.Round(valor, decimales, MidpointRounding.AwayFromZero);
    }

    public static int ContarDecimales(decimal valor)
    {
        var texto = valor.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var punto = texto.IndexOf('.');
        if (punto < 0) return 0;
        return texto[(punto + 1)..].TrimEnd('0').Length;
    }
}
