namespace BovedaWMS.Application.Almacen;

/// <summary>Error del módulo Almacén con código estable para ProblemDetails (api-rest.md).</summary>
public class AlmacenException(string code, string message, int httpStatus = 400) : Exception(message)
{
    public string Code { get; } = code;
    public int HttpStatus { get; } = httpStatus;

    public static AlmacenException DatosInvalidos(string mensaje) =>
        new("DATOS_INVALIDOS", mensaje, 400);

    public static AlmacenException NoEncontrado(string mensaje = "Recurso no encontrado en tu empresa.") =>
        new("NO_ENCONTRADO", mensaje, 404);

    public static AlmacenException CodigoAlmacenDuplicado(string codigo) =>
        new("ALMACEN_CODIGO_DUPLICADO", $"Ya existe un almacén con el código «{codigo}» en tu empresa.", 409);

    public static AlmacenException AlmacenConPedidosAbiertos(string codigo) =>
        new("ALMACEN_CON_PEDIDOS_ABIERTOS",
            $"El almacén «{codigo}» tiene pedidos abiertos y no puede desactivarse.", 409);

    public static AlmacenException TaxonomiaZonaDuplicada(string nombre) =>
        new("TAXONOMIA_ZONA_DUPLICADA", $"Ya existe una zona de taxonomía «{nombre}» en tu empresa.", 409);

    public static AlmacenException TaxonomiaPuntoDuplicado(string codigo) =>
        new("TAXONOMIA_PUNTO_DUPLICADO", $"Ya existe un punto de taxonomía «{codigo}» en tu empresa.", 409);

    public static AlmacenException TaxonomiaPuntoEnUso() =>
        new("TAXONOMIA_PUNTO_EN_USO",
            "La asignación no se puede quitar porque un almacén de la empresa usa ese punto en esa zona de taxonomía.", 409);

    public static AlmacenException ZonaTaxonomiaDuplicada() =>
        new("ZONA_TAXONOMIA_DUPLICADA",
            "El almacén ya tiene una zona / área con esa zona de taxonomía.", 409);

    public static AlmacenException UbicacionTaxonomiaDuplicada() =>
        new("UBICACION_TAXONOMIA_DUPLICADA",
            "La zona / área ya tiene un punto de almacenaje con ese punto de taxonomía.", 409);

    public static AlmacenException UbicacionPuntoFueraDeZona() =>
        new("UBICACION_PUNTO_FUERA_DE_ZONA",
            "El punto de taxonomía no está asignado a la zona de taxonomía de esta zona / área.", 400);
}
