using BovedaWMS.Domain.Identidad;

namespace BovedaWMS.Domain.Pedidos;

/// <summary>
/// Tabla de transiciones de estado de los pedidos (R-09) y el actor
/// autorizado por rol. Es el único lugar donde se define el mapa; lo
/// consumen Fase 1 y Fase 2 (la asignación de transportistas llega en
/// spec-007).
/// </summary>
public static class TransaccionesPedido
{
    /// <summary>Transición del mapa con su actor permitido y requisitos.</summary>
    public sealed record Transaccion(
        string? EstadoOrigen,
        string EstadoNuevo,
        IReadOnlyList<string> Actores,
        bool RequiereMotivo,
        bool SoloDesdeFase1);

    /// <summary>Estados desde los que pueden salir las salidas excepcionales (Fase 1).</summary>
    private static readonly HashSet<string> EstadosFase1 = new()
    {
        EstadosPedido.Registrado,
        EstadosPedido.Validado,
        EstadosPedido.EnPreparacion,
        EstadosPedido.Preparado,
    };

    private static readonly Dictionary<string, Transaccion> Transacciones = new()
    {
        ["Registrado→Validado"] = new(EstadosPedido.Registrado, EstadosPedido.Validado,
            new[] { Roles.Supervisor, Roles.Administrador }, false, false),
        ["Validado→En preparación"] = new(EstadosPedido.Validado, EstadosPedido.EnPreparacion,
            new[] { Roles.Operario, Roles.Supervisor }, false, false),
        ["En preparación→Preparado"] = new(EstadosPedido.EnPreparacion, EstadosPedido.Preparado,
            new[] { Roles.Operario }, false, false),
        ["Preparado→Asignado a transportista"] = new(EstadosPedido.Preparado, EstadosPedido.AsignadoATransportista,
            new[] { Roles.Supervisor, Roles.Administrador }, false, false),
        ["Asignado a transportista→Recogido"] = new(EstadosPedido.AsignadoATransportista, EstadosPedido.Recogido,
            new[] { Roles.Transportista }, false, false),
        ["Recogido→En ruta"] = new(EstadosPedido.Recogido, EstadosPedido.EnRuta,
            new[] { Roles.Transportista }, false, false),
        ["En ruta→Entregado"] = new(EstadosPedido.EnRuta, EstadosPedido.Entregado,
            new[] { Roles.Transportista }, false, false),
    };

    // Salidas excepcionales: solo desde estados de Fase 1 (R-09).
    private static readonly Dictionary<string, Transaccion> Salidas = new()
    {
        [EstadosPedido.Cancelado] = new(null, EstadosPedido.Cancelado,
            new[] { Roles.Supervisor, Roles.Administrador }, true, true),
        [EstadosPedido.Devuelto] = new(null, EstadosPedido.Devuelto,
            new[] { Roles.Supervisor }, false, true),
    };

    /// <summary>Todas las transiciones definidas en el mapa.</summary>
    public static IReadOnlyList<Transaccion> ObtenerTransacciones()
    {
        var todas = new List<Transaccion>();
        foreach (var transaccion in Transacciones.Values)
            todas.Add(transaccion);
        foreach (var transaccion in Salidas.Values)
            todas.Add(transaccion);
        return todas;
    }

    /// <summary>Indica si existe una transición desde→a.</summary>
    public static bool TieneTransaccion(string estadoOrigen, string estadoNuevo) =>
        ObtenerTransaccion(estadoOrigen, estadoNuevo) is not null;

    /// <summary>
    /// La transición definida desde→a, o null si no existe. Para
    /// Cancelado/Devuelto la salida solo procede desde estados de Fase 1.
    /// </summary>
    public static Transaccion? ObtenerTransaccion(string estadoOrigen, string estadoNuevo)
    {
        if (estadoNuevo is EstadosPedido.Cancelado or EstadosPedido.Devuelto)
        {
            if (estadoOrigen is null || !EstadosFase1.Contains(estadoOrigen))
                return null;
            return Salidas.TryGetValue(estadoNuevo, out var salida) ? salida : null;
        }

        return Transacciones.TryGetValue($"{estadoOrigen}→{estadoNuevo}", out var transaccion)
            ? transaccion
            : null;
    }

    /// <summary>Indica si el actor está entre los actores permitidos para la transición.</summary>
    public static bool TieneActor(string estadoOrigen, string estadoNuevo, string actorRol)
    {
        var transaccion = ObtenerTransaccion(estadoOrigen, estadoNuevo);
        return transaccion is not null && transaccion.Actores.Contains(actorRol);
    }
}
