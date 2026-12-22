import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import Swal from 'sweetalert2'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { Drawer } from '../../../components/ui/Drawer.tsx'
import { StatusBadge } from '../../../components/ui/StatusBadge.tsx'
import { Timeline, type TimelineItem } from '../../../components/ui/Timeline.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  cerrarIncidencia,
  crearIncidencia,
  listarIncidenciasPedido,
  obtenerEventosPedido,
  obtenerPedido,
  resolverIncidencia,
  transicionarPedido,
} from '../api.ts'

function formatearFechaSolo(iso: string | null): string | null {
  if (!iso) return null
  const [anio, mes, dia] = iso.slice(0, 10).split('-')
  if (!anio || !mes || !dia) return iso
  return `${dia}/${mes}/${anio}`
}

function formatearCantidad(valor: number, decimales: number): string {
  if (decimales <= 0) return String(Math.round(valor))
  const factor = 10 ** decimales
  const escalado = Math.round(valor * factor)
  const entero = Math.floor(escalado / factor)
  const resto = escalado % factor
  const fraccion = String(resto).padStart(decimales, '0').replace(/0+$/, '')
  return fraccion ? `${entero}.${fraccion}` : String(entero)
}

/** Detalle del pedido con trazabilidad, transiciones por rol e incidencias (spec-005). */
export function PedidoDetallePage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const queryClient = useQueryClient()

  const esAdmin = user?.roles.includes('Administrador') ?? false
  const esSupervisor = user?.roles.includes('Supervisor') ?? false
  const esOperario = user?.roles.includes('Operario') ?? false
  const puedeEditar = esAdmin || esSupervisor
  const puedeValidarOCancelar = esAdmin || esSupervisor
  const puedeIniciarPrep = esOperario || esSupervisor
  const puedePreparar = esOperario
  const puedeResolverOCerrarIncidencia = esAdmin || esSupervisor

  // Modales y Drawers
  const [transicionDrawerOpen, setTransicionDrawerOpen] = useState(false)
  const [estadoNuevoDestino, setEstadoNuevoDestino] = useState('')
  const [notaTransicion, setNotaTransicion] = useState('')
  const [motivoCancelacion, setMotivoCancelacion] = useState('')
  const [formError, setFormError] = useState<string | null>(null)

  const [incidenciaDrawerOpen, setIncidenciaDrawerOpen] = useState(false)
  const [tipoIncidencia, setTipoIncidencia] = useState('')
  const [descripcionIncidencia, setDescripcionIncidencia] = useState('')

  const [resolverDrawerOpen, setResolverDrawerOpen] = useState(false)
  const [incidenciaAResolverId, setIncidenciaAResolverId] = useState<string | null>(null)
  const [resolucionTexto, setResolucionTexto] = useState('')

  const pedidoQuery = useQuery({
    queryKey: ['pedido', id],
    queryFn: () => obtenerPedido(id!),
    enabled: Boolean(id),
  })

  const eventosQuery = useQuery({
    queryKey: ['eventos-pedido', id],
    queryFn: () => obtenerEventosPedido(id!),
    enabled: Boolean(id),
  })

  const incidenciasQuery = useQuery({
    queryKey: ['incidencias-pedido', id],
    queryFn: () => listarIncidenciasPedido(id!),
    enabled: Boolean(id),
  })

  const transicionarMutation = useMutation({
    mutationFn: (datos: { estadoNuevo: string; nota?: string; motivo?: string }) =>
      transicionarPedido(id!, datos),
    onSuccess: (pedidoActualizado) => {
      queryClient.setQueryData(['pedido', id], pedidoActualizado)
      void queryClient.invalidateQueries({ queryKey: ['eventos-pedido', id] })
      void queryClient.invalidateQueries({ queryKey: ['pedidos'] })
      setTransicionDrawerOpen(false)
      setNotaTransicion('')
      setMotivoCancelacion('')
      setFormError(null)
      void Swal.fire({
        icon: 'success',
        title: 'Estado actualizado',
        text: `El pedido ahora está en "${pedidoActualizado.estado}".`,
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo cambiar el estado.')
    },
  })

  const crearIncidenciaMutation = useMutation({
    mutationFn: (datos: { tipo: string; descripcion: string }) =>
      crearIncidencia(id!, datos),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['incidencias-pedido', id] })
      setIncidenciaDrawerOpen(false)
      setTipoIncidencia('')
      setDescripcionIncidencia('')
      setFormError(null)
      void Swal.fire({
        icon: 'success',
        title: 'Incidencia registrada',
        text: 'La incidencia se ha registrado correctamente.',
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo registrar la incidencia.')
    },
  })

  const resolverIncidenciaMutation = useMutation({
    mutationFn: (datos: { incidenciaId: string; resolucion: string }) =>
      resolverIncidencia(datos.incidenciaId, { resolucion: datos.resolucion }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['incidencias-pedido', id] })
      setResolverDrawerOpen(false)
      setIncidenciaAResolverId(null)
      setResolucionTexto('')
      setFormError(null)
      void Swal.fire({
        icon: 'success',
        title: 'Incidencia resuelta',
        text: 'La incidencia ha sido marcada como resuelta.',
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo resolver la incidencia.')
    },
  })

  const cerrarIncidenciaMutation = useMutation({
    mutationFn: (incidenciaId: string) => cerrarIncidencia(incidenciaId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['incidencias-pedido', id] })
      void Swal.fire({
        icon: 'success',
        title: 'Incidencia cerrada',
        text: 'La incidencia ha sido cerrada.',
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo cerrar',
        text: err instanceof ApiError ? err.message : 'Error al cerrar la incidencia.',
      })
    },
  })

  if (pedidoQuery.isLoading) {
    return <p className="text-sm text-slate-500">Cargando pedido…</p>
  }
  if (pedidoQuery.isError || !pedidoQuery.data) {
    return (
      <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
        {pedidoQuery.error instanceof ApiError
          ? pedidoQuery.error.message
          : 'No se pudo cargar el pedido.'}
      </p>
    )
  }

  const pedido = pedidoQuery.data
  const eventos = eventosQuery.data?.items ?? []
  const incidencias = incidenciasQuery.data?.items ?? []

  const timelineItems: TimelineItem[] = eventos.map((ev) => {
    const estadoTxt = ev.estadoAnterior
      ? `${ev.estadoAnterior} → ${ev.estadoNuevo}`
      : ev.estadoNuevo
    const detalleTxt = `Actor: ${ev.actorRol}${ev.nota ? ` · Nota: ${ev.nota}` : ''}`
    const fechaTxt = new Date(ev.creadoEn).toLocaleString('es-PE')
    return {
      etiqueta: estadoTxt,
      detalle: detalleTxt,
      fecha: fechaTxt,
    }
  })

  const abrirTransicion = (estado: string) => {
    setEstadoNuevoDestino(estado)
    setNotaTransicion('')
    setMotivoCancelacion('')
    setFormError(null)
    setTransicionDrawerOpen(true)
  }

  const handleCancelarClick = async () => {
    const result = await Swal.fire({
      icon: 'warning',
      title: '¿Cancelar este pedido?',
      text: 'Esta acción es irreversible y requiere un motivo obligatorio.',
      showCancelButton: true,
      confirmButtonText: 'Sí, continuar para cancelar',
      cancelButtonText: 'Volver',
      confirmButtonColor: '#dc2626',
      focusCancel: true,
    })
    if (result.isConfirmed) {
      abrirTransicion('Cancelado')
    }
  }

  const handleSubmitTransicion = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    if (estadoNuevoDestino === 'Cancelado' && !motivoCancelacion.trim()) {
      setFormError('El motivo de cancelación es obligatorio.')
      return
    }
    transicionarMutation.mutate({
      estadoNuevo: estadoNuevoDestino,
      nota: notaTransicion.trim() || undefined,
      motivo: motivoCancelacion.trim() || undefined,
    })
  }

  const handleCrearIncidenciaSubmit = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    if (!tipoIncidencia.trim() || !descripcionIncidencia.trim()) {
      setFormError('El tipo y la descripción son obligatorios.')
      return
    }
    crearIncidenciaMutation.mutate({
      tipo: tipoIncidencia.trim(),
      descripcion: descripcionIncidencia.trim(),
    })
  }

  const handleResolverSubmit = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    if (!incidenciaAResolverId || !resolucionTexto.trim()) {
      setFormError('La resolución es obligatoria.')
      return
    }
    resolverIncidenciaMutation.mutate({
      incidenciaId: incidenciaAResolverId,
      resolucion: resolucionTexto.trim(),
    })
  }

  const handleCerrarIncidencia = async (incidenciaId: string) => {
    const res = await Swal.fire({
      icon: 'question',
      title: '¿Cerrar incidencia?',
      text: 'La incidencia pasará a estado cerrada.',
      showCancelButton: true,
      confirmButtonText: 'Sí, cerrar',
      cancelButtonText: 'Cancelar',
    })
    if (res.isConfirmed) {
      cerrarIncidenciaMutation.mutate(incidenciaId)
    }
  }

  return (
    <section className="mx-auto max-w-5xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="font-mono text-2xl font-semibold text-slate-900">
              {pedido.numero}
            </h1>
            <StatusBadge estado={pedido.estado} />
          </div>
          <p className="mt-1 text-sm text-slate-500">
            Registrado el {new Date(pedido.creadoEn).toLocaleString('es-PE')}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Link
            to="/pedidos"
            className="rounded-md border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Volver al listado
          </Link>
          {puedeEditar && pedido.estado === 'Registrado' && (
            <Link
              to={`/pedidos/${pedido.id}/editar`}
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
            >
              Editar pedido
            </Link>
          )}
        </div>
      </div>

      {/* Botones de Transición por Estado y Rol */}
      <div className="mt-5 flex flex-wrap gap-2 rounded-lg border border-slate-200 bg-slate-50 p-4">
        <span className="self-center text-xs font-semibold uppercase tracking-wider text-slate-500 mr-2">
          Acciones de estado:
        </span>
        {pedido.estado === 'Registrado' && puedeValidarOCancelar && (
          <>
            <button
              type="button"
              onClick={() => abrirTransicion('Validado')}
              className="rounded-md bg-blue-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-blue-500"
            >
              Validar pedido
            </button>
          </>
        )}
        {pedido.estado === 'Validado' && puedeIniciarPrep && (
          <button
            type="button"
            onClick={() => abrirTransicion('En preparación')}
            className="rounded-md bg-amber-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-amber-500"
          >
            Iniciar preparación
          </button>
        )}
        {pedido.estado === 'En preparación' && puedePreparar && (
          <button
            type="button"
            onClick={() => abrirTransicion('Preparado')}
            className="rounded-md bg-teal-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-teal-500"
          >
            Marcar como Preparado
          </button>
        )}
        {pedido.estado === 'Preparado' && puedeValidarOCancelar && (
          <button
            type="button"
            onClick={() => abrirTransicion('Asignado a transportista')}
            className="rounded-md bg-violet-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-violet-500"
          >
            Asignar a transportista
          </button>
        )}
        {['Registrado', 'Validado', 'En preparación', 'Preparado'].includes(pedido.estado) &&
          puedeValidarOCancelar && (
            <button
              type="button"
              onClick={handleCancelarClick}
              className="rounded-md bg-red-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-red-500"
            >
              Cancelar pedido
            </button>
          )}
        {esOperario && !['Cancelado', 'Entregado', 'Devuelto'].includes(pedido.estado) && (
          <button
            type="button"
            onClick={() => {
              setTipoIncidencia('')
              setDescripcionIncidencia('')
              setFormError(null)
              setIncidenciaDrawerOpen(true)
            }}
            className="rounded-md border border-orange-300 bg-orange-50 px-3 py-1.5 text-sm font-medium text-orange-700 hover:bg-orange-100 ml-auto"
          >
            Registrar incidencia
          </button>
        )}
      </div>

      <div className="mt-5 grid gap-4 rounded-lg border border-slate-200 bg-white p-5 md:grid-cols-2">
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">Cliente</p>
          <p className="mt-1 text-sm font-medium text-slate-900">{pedido.clienteNombre}</p>
        </div>
        <div>
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
            Almacén de origen
          </p>
          <p className="mt-1 text-sm font-medium text-slate-900">
            {pedido.almacenCodigo} · {pedido.almacenNombre}
          </p>
        </div>
        <div className="md:col-span-2">
          <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
            Dirección de entrega
          </p>
          <p className="mt-1 text-sm text-slate-800">{pedido.direccionEntrega}</p>
        </div>
        {(pedido.ventanaEntregaInicio || pedido.ventanaEntregaFin) && (
          <div className="md:col-span-2">
            <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
              Ventana de entrega
            </p>
            <p className="mt-1 text-sm text-slate-800">
              {formatearFechaSolo(pedido.ventanaEntregaInicio) ?? 'Sin inicio'}
              {' → '}
              {formatearFechaSolo(pedido.ventanaEntregaFin) ?? 'Sin fin'}
            </p>
          </div>
        )}
        {pedido.notas && (
          <div className="md:col-span-2">
            <p className="text-xs font-medium uppercase tracking-wide text-slate-500">Notas</p>
            <p className="mt-1 whitespace-pre-wrap text-sm text-slate-800">{pedido.notas}</p>
          </div>
        )}
        {pedido.motivoCancelacion && (
          <div className="md:col-span-2">
            <p className="text-xs font-medium uppercase tracking-wide text-slate-500">
              Motivo de cancelación
            </p>
            <p className="mt-1 text-sm text-red-700">{pedido.motivoCancelacion}</p>
          </div>
        )}
      </div>

      {/* Líneas del pedido */}
      <div className="mt-5 rounded-lg border border-slate-200 bg-white">
        <div className="border-b border-slate-200 px-5 py-3">
          <h2 className="text-base font-semibold text-slate-900">Líneas del pedido</h2>
        </div>
        <div className="overflow-x-auto">
          <table className="min-w-full text-sm">
            <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
              <tr>
                <th className="px-4 py-3 font-medium">SKU</th>
                <th className="px-4 py-3 font-medium">Producto</th>
                <th className="px-4 py-3 font-medium">Unidad</th>
                <th className="px-4 py-3 text-right font-medium">Cantidad</th>
              </tr>
            </thead>
            <tbody>
              {pedido.lineas.map((linea) => (
                <tr key={linea.id} className="border-b border-slate-100 last:border-0">
                  <td className="px-4 py-3 font-mono text-xs font-medium text-slate-900">
                    {linea.productoSku}
                  </td>
                  <td className="px-4 py-3 text-slate-800">{linea.productoNombre}</td>
                  <td className="px-4 py-3 text-slate-600">
                    <span className="block font-medium text-slate-800">
                      {linea.unidadMedida} · {linea.unidadMedidaNombre}
                    </span>
                    <span className="block text-xs text-slate-500">
                      mín. {formatearCantidad(linea.cantidadMinima, linea.decimales)} · inc.{' '}
                      {formatearCantidad(linea.incremento, linea.decimales)}
                    </span>
                  </td>
                  <td className="px-4 py-3 text-right font-medium tabular-nums text-slate-900">
                    {formatearCantidad(linea.cantidad, linea.decimales)} {linea.unidadMedida}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>

      {/* Sección de Línea de Tiempo (Trazabilidad) */}
      <div className="mt-5 rounded-lg border border-slate-200 bg-white p-5">
        <h2 className="mb-4 text-base font-semibold text-slate-900">
          Trazabilidad y eventos del pedido
        </h2>
        {eventosQuery.isLoading && <p className="text-sm text-slate-500">Cargando eventos…</p>}
        {eventosQuery.isError && <p className="text-sm text-red-600">No se pudieron cargar los eventos.</p>}
        {eventosQuery.data && <Timeline items={timelineItems} />}
      </div>

      {/* Sección de Incidencias */}
      <div className="mt-5 rounded-lg border border-slate-200 bg-white p-5">
        <div className="flex items-center justify-between mb-4">
          <h2 className="text-base font-semibold text-slate-900">Incidencias del pedido</h2>
          {!esOperario && (
            <button
              type="button"
              onClick={() => {
                setTipoIncidencia('')
                setDescripcionIncidencia('')
                setFormError(null)
                setIncidenciaDrawerOpen(true)
              }}
              className="rounded-md bg-orange-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-orange-500"
            >
              Registrar incidencia
            </button>
          )}
        </div>
        {incidenciasQuery.isLoading && <p className="text-sm text-slate-500">Cargando incidencias…</p>}
        {incidenciasQuery.isError && (
          <p className="text-sm text-red-600">No se pudieron cargar las incidencias.</p>
        )}
        {incidenciasQuery.data && incidencias.length === 0 && (
          <p className="text-sm text-slate-500">No hay incidencias registradas en este pedido.</p>
        )}
        {incidenciasQuery.data && incidencias.length > 0 && (
          <div className="space-y-3">
            {incidencias.map((inc) => (
              <div
                key={inc.id}
                className="rounded-md border border-slate-200 bg-slate-50 p-4 text-sm"
              >
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="font-semibold text-slate-900">
                    {inc.tipo}
                  </span>
                  <span
                    className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${
                      inc.estado === 'abierta'
                        ? 'bg-red-100 text-red-700'
                        : inc.estado === 'resuelta'
                        ? 'bg-teal-100 text-teal-700'
                        : 'bg-slate-200 text-slate-700'
                    }`}
                  >
                    {inc.estado}
                  </span>
                </div>
                <p className="mt-2 text-slate-700">{inc.descripcion}</p>
                {inc.resolucion && (
                  <p className="mt-2 rounded bg-teal-50 p-2 text-xs text-teal-800">
                    <strong>Resolución:</strong> {inc.resolucion}
                  </p>
                )}
                <div className="mt-3 flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
                  <span>Registrada el {new Date(inc.creadoEn).toLocaleString('es-PE')}</span>
                  {inc.estado === 'abierta' && puedeResolverOCerrarIncidencia && (
                    <div className="flex gap-2">
                      <button
                        type="button"
                        onClick={() => {
                          setIncidenciaAResolverId(inc.id)
                          setResolucionTexto('')
                          setFormError(null)
                          setResolverDrawerOpen(true)
                        }}
                        className="rounded bg-teal-600 px-2.5 py-1 font-medium text-white hover:bg-teal-500"
                      >
                        Resolver
                      </button>
                      <button
                        type="button"
                        onClick={() => handleCerrarIncidencia(inc.id)}
                        className="rounded bg-slate-600 px-2.5 py-1 font-medium text-white hover:bg-slate-500"
                      >
                        Cerrar
                      </button>
                    </div>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Drawer de Transición / Cancelación */}
      <Drawer
        open={transicionDrawerOpen}
        title={estadoNuevoDestino === 'Cancelado' ? 'Cancelar pedido' : `Cambiar estado a: ${estadoNuevoDestino}`}
        onClose={() => setTransicionDrawerOpen(false)}
      >
        <form onSubmit={handleSubmitTransicion} className="space-y-4">
          {formError && (
            <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-xs text-red-700">
              {formError}
            </p>
          )}
          {estadoNuevoDestino === 'Cancelado' ? (
            <div>
              <label className="block text-xs font-medium text-slate-700">
                Motivo de cancelación <span className="text-red-600">*</span>
              </label>
              <textarea
                value={motivoCancelacion}
                onChange={(e) => setMotivoCancelacion(e.target.value)}
                rows={3}
                required
                placeholder="Explique el motivo de la cancelación…"
                className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
              />
            </div>
          ) : (
            <div>
              <label className="block text-xs font-medium text-slate-700">
                Nota de transición (opcional)
              </label>
              <textarea
                value={notaTransicion}
                onChange={(e) => setNotaTransicion(e.target.value)}
                rows={2}
                placeholder="Nota u observación opcional…"
                className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
              />
            </div>
          )}
          <div className="flex justify-end gap-2 pt-4 border-t border-slate-200">
            <button
              type="button"
              onClick={() => setTransicionDrawerOpen(false)}
              className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
              Volver
            </button>
            <button
              type="submit"
              disabled={transicionarMutation.isPending}
              className={`rounded-md px-4 py-2 text-sm font-medium text-white ${
                estadoNuevoDestino === 'Cancelado'
                  ? 'bg-red-600 hover:bg-red-500'
                  : 'bg-indigo-600 hover:bg-indigo-500'
              }`}
            >
              {transicionarMutation.isPending ? 'Guardando…' : 'Confirmar transición'}
            </button>
          </div>
        </form>
      </Drawer>

      {/* Drawer de Registrar Incidencia */}
      <Drawer
        open={incidenciaDrawerOpen}
        title="Registrar incidencia"
        onClose={() => setIncidenciaDrawerOpen(false)}
      >
        <form onSubmit={handleCrearIncidenciaSubmit} className="space-y-4">
          {formError && (
            <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-xs text-red-700">
              {formError}
            </p>
          )}
          <div>
            <label className="block text-xs font-medium text-slate-700">
              Tipo de incidencia <span className="text-red-600">*</span>
            </label>
            <input
              type="text"
              maxLength={50}
              required
              value={tipoIncidencia}
              onChange={(e) => setTipoIncidencia(e.target.value)}
              placeholder="Ej. Producto dañado, Faltante…"
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
          </div>
          <div>
            <label className="block text-xs font-medium text-slate-700">
              Descripción <span className="text-red-600">*</span>
            </label>
            <textarea
              rows={4}
              maxLength={1000}
              required
              value={descripcionIncidencia}
              onChange={(e) => setDescripcionIncidencia(e.target.value)}
              placeholder="Detalle de la incidencia…"
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
          </div>
          <div className="flex justify-end gap-2 pt-4 border-t border-slate-200">
            <button
              type="button"
              onClick={() => setIncidenciaDrawerOpen(false)}
              className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={crearIncidenciaMutation.isPending}
              className="rounded-md bg-orange-600 px-4 py-2 text-sm font-medium text-white hover:bg-orange-500"
            >
              {crearIncidenciaMutation.isPending ? 'Registrando…' : 'Guardar incidencia'}
            </button>
          </div>
        </form>
      </Drawer>

      {/* Drawer de Resolver Incidencia */}
      <Drawer
        open={resolverDrawerOpen}
        title="Resolver incidencia"
        onClose={() => setResolverDrawerOpen(false)}
      >
        <form onSubmit={handleResolverSubmit} className="space-y-4">
          {formError && (
            <p role="alert" className="rounded-md border border-red-200 bg-red-50 p-3 text-xs text-red-700">
              {formError}
            </p>
          )}
          <div>
            <label className="block text-xs font-medium text-slate-700">
              Resolución <span className="text-red-600">*</span>
            </label>
            <textarea
              rows={4}
              required
              value={resolucionTexto}
              onChange={(e) => setResolucionTexto(e.target.value)}
              placeholder="Explique cómo se resolvió la incidencia…"
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
          </div>
          <div className="flex justify-end gap-2 pt-4 border-t border-slate-200">
            <button
              type="button"
              onClick={() => setResolverDrawerOpen(false)}
              className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={resolverIncidenciaMutation.isPending}
              className="rounded-md bg-teal-600 px-4 py-2 text-sm font-medium text-white hover:bg-teal-500"
            >
              {resolverIncidenciaMutation.isPending ? 'Guardando…' : 'Resolver incidencia'}
            </button>
          </div>
        </form>
      </Drawer>
    </section>
  )
}
