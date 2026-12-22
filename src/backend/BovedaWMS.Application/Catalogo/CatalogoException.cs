namespace BovedaWMS.Application.Catalogo;

/// <summary>Error del módulo Catálogo con código estable para ProblemDetails (api-rest.md).</summary>
public class CatalogoException(string code, string message, int httpStatus = 400) : Exception(message)
{
    public string Code { get; } = code;
    public int HttpStatus { get; } = httpStatus;

    public static CatalogoException DatosInvalidos(string mensaje) =>
        new("CATALOGO_DATOS_INVALIDOS", mensaje, 400);

    public static CatalogoException NoEncontrado(string mensaje = "Recurso no encontrado en tu empresa.") =>
        new("NO_ENCONTRADO", mensaje, 404);

    public static CatalogoException SkuDuplicado(string sku) =>
        new("SKU_DUPLICADO", $"Ya existe un producto con el SKU «{sku}» en tu empresa.", 409);

    public static CatalogoException LoteCodigoDuplicado(string codigo) =>
        new("LOTE_CODIGO_DUPLICADO", $"Ya existe un lote con el código «{codigo}» para este producto.", 409);

    public static CatalogoException UnidadDatosInvalidos(string mensaje) =>
        new("UNIDAD_DATOS_INVALIDOS", mensaje, 400);

    public static CatalogoException UnidadEnUso(string codigo) =>
        new("UNIDAD_EN_USO",
            $"La unidad de medida «{codigo}» está siendo usada por productos activos y no puede desactivarse.", 409);
}
