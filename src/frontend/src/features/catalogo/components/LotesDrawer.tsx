import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { Drawer } from '../../../components/ui/Drawer.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  crearLote,
  editarLote,
  listarLotes,
  type Lote,
  type Producto,
} from '../api.ts'

const CLASE_INPUT =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500'

function formatearFecha(valor: string | null) {
  return valor ? valor.slice(0, 10) : '—'
}

function valorFecha(valor: string | null) {
  return valor ? valor.slice(0, 10) : ''
}

/**
 * Lotes de un producto (spec-003): sección en drawer lateral. Lectura para
 * roles internos; alta, edición y baja lógica solo para el Administrador.
 */
export function LotesDrawer({
  producto,
  esAdmin,
  onClose,
}: {
  producto: Producto
  esAdmin: boolean
  onClose: () => void
}) {
  const queryClient = useQueryClient()

  const [editando, setEditando] = useState<Lote | 'nuevo' | null>(null)
  const [codigo, setCodigo] = useState('')
  const [fechaElaboracion, setFechaElaboracion] = useState('')
  const [fechaVencimiento, setFechaVencimiento] = useState('')
  const [activo, setActivo] = useState(true)
  const [formError, setFormError] = useState<string | null>(null)

  const lotesQuery = useQuery({
    queryKey: ['lotes', producto.id],
    queryFn: () => listarLotes(producto.id),
  })

  const invalidar = () =>
    queryClient.invalidateQueries({ queryKey: ['lotes', producto.id] })

  const abrirNuevo = () => {
    setEditando('nuevo')
    setCodigo('')
    setFechaElaboracion('')
    setFechaVencimiento('')
    setActivo(true)
    setFormError(null)
  }

  const abrirEdicion = (lote: Lote) => {
    setEditando(lote)
    setCodigo(lote.codigo)
    setFechaElaboracion(valorFecha(lote.fechaElaboracion))
    setFechaVencimiento(valorFecha(lote.fechaVencimiento))
    setActivo(lote.activo)
    setFormError(null)
  }

  const guardarMutation = useMutation({
    mutationFn: () => {
      const datos = {
        codigo,
        fechaElaboracion: fechaElaboracion || null,
        fechaVencimiento: fechaVencimiento || null,
      }
      if (editando === 'nuevo') return crearLote(producto.id, datos)
      if (editando) return editarLote(editando.id, { ...datos, activo })
      throw new Error('Sin lote en edición.')
    },
    onSuccess: async () => {
      await invalidar()
      setEditando(null)
      setFormError(null)
      await Swal.fire({
        icon: 'success',
        title: 'Lote guardado',
        timer: 1800,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(
        err instanceof ApiError ? err.message : 'No se pudo guardar el lote.',
      )
    },
  })

  const activoMutation = useMutation({
    mutationFn: (lote: Lote) =>
      editarLote(lote.id, {
        codigo: lote.codigo,
        fechaElaboracion: lote.fechaElaboracion,
        fechaVencimiento: lote.fechaVencimiento,
        activo: !lote.activo,
      }),
    onSuccess: async (_dato, lote) => {
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: lote.activo ? 'Lote desactivado' : 'Lote reactivado',
        timer: 1800,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo actualizar el lote',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const handleGuardar = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    guardarMutation.mutate()
  }

  const handleCambiarActivo = async (lote: Lote) => {
    if (!lote.activo) {
      activoMutation.mutate(lote)
      return
    }
    const result = await Swal.fire({
      icon: 'warning',
      title: '¿Desactivar este lote?',
      text: `El lote «${lote.codigo}» quedará inactivo y no se borrará su historial.`,
      showCancelButton: true,
      confirmButtonText: 'Sí, desactivar',
      cancelButtonText: 'Cancelar',
      confirmButtonColor: '#dc2626',
      focusCancel: true,
    })
    if (result.isConfirmed) activoMutation.mutate(lote)
  }

  return (
    <Drawer
      open
      title={`Lotes · ${producto.nombre}`}
      onClose={onClose}
    >
      <div className="space-y-4">
        <p className="text-sm text-slate-500">
          SKU <span className="font-medium text-slate-700">{producto.sku}</span>
          {producto.requiereLote
            ? ' · Este producto requiere lote.'
            : ' · Este producto no exige lote, pero puede tener lotes opcionales.'}
        </p>

        {esAdmin && editando === null && (
          <button
            type="button"
            onClick={abrirNuevo}
            className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
          >
            Nuevo lote
          </button>
        )}

        {esAdmin && editando !== null && (
          <form
            onSubmit={handleGuardar}
            className="space-y-3 rounded-md border border-slate-200 bg-slate-50 p-4"
          >
            <h3 className="text-sm font-semibold text-slate-900">
              {editando === 'nuevo' ? 'Nuevo lote' : `Editar lote «${editando.codigo}»`}
            </h3>
            {formError && (
              <p
                role="alert"
                className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700"
              >
                {formError}
              </p>
            )}
            <div>
              <label
                htmlFor="lote-codigo"
                className="block text-sm font-medium text-slate-700"
              >
                Código de lote
              </label>
              <input
                id="lote-codigo"
                required
                maxLength={50}
                value={codigo}
                onChange={(e) => setCodigo(e.target.value)}
                className={CLASE_INPUT}
                placeholder="Ej. L-2026-01"
              />
            </div>
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label
                  htmlFor="lote-elaboracion"
                  className="block text-sm font-medium text-slate-700"
                >
                  Elaboración
                </label>
                <input
                  id="lote-elaboracion"
                  type="date"
                  value={fechaElaboracion}
                  onChange={(e) => setFechaElaboracion(e.target.value)}
                  className={CLASE_INPUT}
                />
                <p className="mt-1 text-xs text-slate-400">Opcional</p>
              </div>
              <div>
                <label
                  htmlFor="lote-vencimiento"
                  className="block text-sm font-medium text-slate-700"
                >
                  Vencimiento
                </label>
                <input
                  id="lote-vencimiento"
                  type="date"
                  value={fechaVencimiento}
                  onChange={(e) => setFechaVencimiento(e.target.value)}
                  className={CLASE_INPUT}
                />
                <p className="mt-1 text-xs text-slate-400">Opcional</p>
              </div>
            </div>
            {editando !== 'nuevo' && (
              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  checked={activo}
                  onChange={(e) => setActivo(e.target.checked)}
                  className="h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
                />
                Lote activo
              </label>
            )}
            <div className="flex justify-end gap-2 pt-1">
              <button
                type="button"
                onClick={() => setEditando(null)}
                className="rounded-md border border-slate-300 px-3 py-1.5 text-sm font-medium text-slate-700 hover:bg-white"
              >
                Cancelar
              </button>
              <button
                type="submit"
                disabled={guardarMutation.isPending}
                className="rounded-md bg-indigo-600 px-3 py-1.5 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
              >
                {guardarMutation.isPending ? 'Guardando…' : 'Guardar lote'}
              </button>
            </div>
          </form>
        )}

        {lotesQuery.isLoading && (
          <p className="text-sm text-slate-500">Cargando lotes…</p>
        )}
        {lotesQuery.isError && (
          <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
            {lotesQuery.error instanceof ApiError
              ? lotesQuery.error.message
              : 'No se pudieron cargar los lotes.'}
          </p>
        )}

        {lotesQuery.data && (
          <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
            <table className="min-w-full text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
                <tr>
                  <th className="px-3 py-2 font-medium">Código</th>
                  <th className="px-3 py-2 font-medium">Elaboración</th>
                  <th className="px-3 py-2 font-medium">Vencimiento</th>
                  <th className="px-3 py-2 font-medium">Estado</th>
                  {esAdmin && <th className="px-3 py-2 font-medium">Acciones</th>}
                </tr>
              </thead>
              <tbody>
                {lotesQuery.data.map((lote) => (
                  <tr
                    key={lote.id}
                    className="border-b border-slate-100 last:border-0"
                  >
                    <td className="px-3 py-2 font-medium text-slate-900">
                      {lote.codigo}
                    </td>
                    <td className="px-3 py-2 text-slate-600">
                      {formatearFecha(lote.fechaElaboracion)}
                    </td>
                    <td className="px-3 py-2 text-slate-600">
                      {formatearFecha(lote.fechaVencimiento)}
                    </td>
                    <td className="px-3 py-2">
                      {lote.activo ? (
                        <span className="rounded-full bg-green-100 px-2 py-0.5 text-xs font-medium text-green-700">
                          Activo
                        </span>
                      ) : (
                        <span className="rounded-full bg-slate-100 px-2 py-0.5 text-xs font-medium text-slate-600">
                          Inactivo
                        </span>
                      )}
                    </td>
                    {esAdmin && (
                      <td className="px-3 py-2">
                        <div className="flex gap-2">
                          <button
                            type="button"
                            onClick={() => abrirEdicion(lote)}
                            className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                          >
                            Editar
                          </button>
                          <button
                            type="button"
                            onClick={() => void handleCambiarActivo(lote)}
                            className={
                              lote.activo
                                ? 'rounded-md border border-red-300 px-2.5 py-1 text-xs font-medium text-red-700 hover:bg-red-50'
                                : 'rounded-md border border-indigo-300 px-2.5 py-1 text-xs font-medium text-indigo-700 hover:bg-indigo-50'
                            }
                          >
                            {lote.activo ? 'Desactivar' : 'Reactivar'}
                          </button>
                        </div>
                      </td>
                    )}
                  </tr>
                ))}
                {lotesQuery.data.length === 0 && (
                  <tr>
                    <td
                      colSpan={esAdmin ? 5 : 4}
                      className="px-3 py-5 text-center text-sm text-slate-500"
                    >
                      Este producto aún no tiene lotes.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </Drawer>
  )
}
