namespace BovedaWMS.Application.Trazabilidad;

/// <summary>Error del módulo Trazabilidad con código estable para ProblemDetails (api-rest.md).</summary>
public class TrazabilidadException(string code, string message, int httpStatus = 400) : Exception(message)
{
    public string Code { get; } = code;
    public int HttpStatus { get; } = httpStatus;

    public static TrazabilidadException DatosInvalidos(string mensaje) =>
        new("INCIDENCIA_DATAS_INVALIDOS", mensaje, 400);

    public static TrazabilidadException NoEncontrado(string mensaje = "Recurso no encontrado en tu empresa.") =>
        new("INCIDENCIA_NO_ENCONTRADO", mensaje, 404);

    public static TrazabilidadException EstadoInvalido() =>
        new("INCIDENCIA_ESTADO_INVALIDA",
            "La incidencia no está en un estado permitido para esta operación.", 409);
}
