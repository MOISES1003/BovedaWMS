import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { StatusBadge } from '../../../components/ui/StatusBadge.tsx'
import { ApiError } from '../../../lib/api.ts'
import { obtenerPedido } from '../api.ts'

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

/** Detalle del pedido (spec-004): cabecera, estado y líneas; acciones en spec-005. */
export function PedidoDetallePage() {
  const { id } = useParams<{ id: string }>()
  const { user } = useAuth()
  const puedeEditar =
    user?.roles.some((r) => r === 'Administrador' || r === 'Supervisor') ?? false

  const pedidoQuery = useQuery({
    queryKey: ['pedido', id],
    queryFn: () => obtenerPedido(id!),
    enabled: Boolean(id),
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
    </section>
  )
}
