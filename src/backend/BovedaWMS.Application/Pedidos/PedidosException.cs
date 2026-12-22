namespace BovedaWMS.Application.Pedidos;

/// <summary>Error del módulo Pedidos con código estable para ProblemDetails (api-rest.md).</summary>
public class PedidosException(string code, string message, int httpStatus = 400) : Exception(message)
{
    public string Code { get; } = code;
    public int HttpStatus { get; } = httpStatus;

    public static PedidosException DatosInvalidos(string mensaje) =>
        new("PEDIDOS_DATOS_INVALIDOS", mensaje, 400);

    public static PedidosException NoEncontrado(string mensaje = "Recurso no encontrado en tu empresa.") =>
        new("NO_ENCONTRADO", mensaje, 404);

    public static PedidosException PedidoNoEditable() =>
        new("PEDIDO_NO_EDITABLE", "Solo se puede editar un pedido en estado «Registrado».", 409);

    public static PedidosException PedidoTransicionInvalida() =>
        new("PEDIDO_TRANSICION_INVALIDA", "La transición de estado no está permitida para este pedido.", 409);
}
