using BovedaWMS.Domain.Identidad;
using BovedaWMS.Domain.Pedidos;

namespace BovedaWMS.Tests;

/// <summary>Mapa de transiciones de la spec-005 (T2): tabla completa,
/// actores por rol y restricciones de Fase 1.</summary>
public class TransaccionesPedidoMapaTests
{
    [Fact]
    public void TieneTransaccion_CubreLaTablaCompleta()
    {
        // Transiciones de la cadena de preparación (Fase 1 y definidas).
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Registrado, EstadosPedido.Validado));
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Validado, EstadosPedido.EnPreparacion));
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.EnPreparacion, EstadosPedido.Preparado));
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Preparado, EstadosPedido.AsignadoATransportista));
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.AsignadoATransportista, EstadosPedido.Recogido));
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Recogido, EstadosPedido.EnRuta));
        Assert.True(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.EnRuta, EstadosPedido.Entregado));

        // Cancelado y Devuelto: solo desde estados de Fase 1.
        foreach (var estadoFase1 in new[]
        {
            EstadosPedido.Registrado, EstadosPedido.Validado,
            EstadosPedido.EnPreparacion, EstadosPedido.Preparado,
        })
        {
            Assert.True(TransaccionesPedido.TieneTransaccion(estadoFase1, EstadosPedido.Cancelado));
            Assert.True(TransaccionesPedido.TieneTransaccion(estadoFase1, EstadosPedido.Devuelto));
        }
    }

    [Fact]
    public void TieneTransaccion_RechazaLasNoDefinidasYFueraDeFase1()
    {
        // Saltos que no están en la tabla.
        Assert.False(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Registrado, EstadosPedido.Preparado));
        Assert.False(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Validado, EstadosPedido.Registrado));
        // Salidas excepcionales solo desde Fase 1.
        Assert.False(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.EnRuta, EstadosPedido.Cancelado));
        Assert.False(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.AsignadoATransportista, EstadosPedido.Devuelto));
        // Destino desconocido.
        Assert.False(TransaccionesPedido.TieneTransaccion(
            EstadosPedido.Registrado, "Estado inventado"));
    }

    [Fact]
    public void TieneActor_RespetaLaTablaDeActores()
    {
        // Registrado → Validado: Supervisor/Administrador.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Validado, Roles.Supervisor));
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Validado, Roles.Administrador));
        Assert.False(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Validado, Roles.Operario));
        // Validado → En preparación: Operario/Supervisor.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Validado, EstadosPedido.EnPreparacion, Roles.Operario));
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Validado, EstadosPedido.EnPreparacion, Roles.Supervisor));
        Assert.False(TransaccionesPedido.TieneActor(
            EstadosPedido.Validado, EstadosPedido.EnPreparacion, Roles.Transportista));
        // En preparación → Preparado: solo Operario.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.EnPreparacion, EstadosPedido.Preparado, Roles.Operario));
        Assert.False(TransaccionesPedido.TieneActor(
            EstadosPedido.EnPreparacion, EstadosPedido.Preparado, Roles.Supervisor));
        // Preparado → Asignado a transportista: Supervisor/Administrador.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Preparado, EstadosPedido.AsignadoATransportista, Roles.Administrador));
        // Asignado → Recogido: solo Transportista.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.AsignadoATransportista, EstadosPedido.Recogido, Roles.Transportista));
        Assert.False(TransaccionesPedido.TieneActor(
            EstadosPedido.AsignadoATransportista, EstadosPedido.Recogido, Roles.Operario));
        // Recogido → En ruta y En ruta → Entregado: solo Transportista.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Recogido, EstadosPedido.EnRuta, Roles.Transportista));
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.EnRuta, EstadosPedido.Entregado, Roles.Transportista));
        // Cancelado: Supervisor/Administrador; Devuelto: solo Supervisor.
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Cancelado, Roles.Supervisor));
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Cancelado, Roles.Administrador));
        Assert.False(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Cancelado, Roles.Operario));
        Assert.True(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Devuelto, Roles.Supervisor));
        Assert.False(TransaccionesPedido.TieneActor(
            EstadosPedido.Registrado, EstadosPedido.Devuelto, Roles.Administrador));
    }

    [Fact]
    public void RequiereMotivo_SoloCancelado()
    {
        foreach (var transaccion in TransaccionesPedido.ObtenerTransacciones())
        {
            if (transaccion.EstadoNuevo == EstadosPedido.Cancelado)
            {
                Assert.True(transaccion.RequiereMotivo);
                Assert.True(transaccion.SoloDesdeFase1);
            }
            else
            {
                Assert.False(transaccion.RequiereMotivo);
            }
        }

        // Cancelado no procede desde estados de Fase 2.
        Assert.Null(TransaccionesPedido.ObtenerTransaccion(
            EstadosPedido.EnRuta, EstadosPedido.Cancelado));
        // Devuelto tampoco.
        Assert.Null(TransaccionesPedido.ObtenerTransaccion(
            EstadosPedido.AsignadoATransportista, EstadosPedido.Devuelto));

        // Desde un estado de Fase 1 sí.
        var cancelado = TransaccionesPedido.ObtenerTransaccion(
            EstadosPedido.Registrado, EstadosPedido.Cancelado);
        Assert.NotNull(cancelado);
        Assert.Equal(EstadosPedido.Cancelado, cancelado!.EstadoNuevo);
        Assert.Contains(Roles.Supervisor, cancelado.Actores);
        Assert.Contains(Roles.Administrador, cancelado.Actores);
    }
}
