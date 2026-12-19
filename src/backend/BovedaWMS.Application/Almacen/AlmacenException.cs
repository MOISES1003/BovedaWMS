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

    public static AlmacenException NombreZonaDuplicado(string nombre) =>
        new("ZONA_NOMBRE_DUPLICADO", $"Ya existe una zona «{nombre}» en este almacén.", 409);

    public static AlmacenException CodigoUbicacionDuplicado(string codigo) =>
        new("UBICACION_CODIGO_DUPLICADO", $"Ya existe una ubicación «{codigo}» en esta zona.", 409);

    public static AlmacenException AlmacenConPedidosAbiertos(string codigo) =>
        new("ALMACEN_CON_PEDIDOS_ABIERTOS",
            $"El almacén «{codigo}» tiene pedidos abiertos y no puede desactivarse.", 409);
}
