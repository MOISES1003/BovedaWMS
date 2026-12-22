import { useMemo, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { Drawer } from '../../../components/ui/Drawer.tsx'
import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  configurarUnidad,
  listarUnidadesEmpresa,
  listarUnidadesMaestras,
  type UnidadMedidaEmpresa,
  type UnidadMedidaMaestra,
} from '../api.ts'

const inputClass =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500'
const btnPrimario =
  'rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60'
const btnSecundario =
  'rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50'
const btnPeligro =
  'rounded-md border border-red-300 px-3 py-1.5 text-xs font-medium text-red-700 hover:bg-red-50'

const OPCIONES_DECIMALES = ['0', '1', '2', '3'].map((d) => ({
  value: d,
  label: d === '0' ? '0 (sin decimales)' : `${d} decimal${d === '1' ? '' : 'es'}`,
}))

interface FilaUnidad {
  id: string
  codigo: string
  nombre: string
  descripcion: string
  admiteDecimales: boolean
  decimalesSugeridos: number
  cantidadMinimaSugerida: number
  incrementoSugerido: number
  config: UnidadMedidaEmpresa | undefined
}

function contarDecimales(valor: number): number {
  if (!Number.isFinite(valor)) return 0
  const texto = String(valor)
  if (texto.includes('e-')) return Number(texto.split('e-')[1] ?? 0)
  return texto.split('.')[1]?.replace(/0+$/, '').length ?? 0
}

/**
 * Unidades de medida (ADR-0009): catálogo maestro global con la
 * configuración de la empresa (decimales, mínimo, incremento y estado).
 * Administrador configura y da de baja lógica con SweetAlert; el resto de
 * roles internos solo consulta.
 */
export function UnidadesPage() {
  const { user } = useAuth()
  const esAdmin = user?.roles.includes('Administrador') ?? false
  const queryClient = useQueryClient()

  const [drawerUnidad, setDrawerUnidad] = useState<FilaUnidad | null>(null)
  const [decimales, setDecimales] = useState('0')
  const [cantidadMinima, setCantidadMinima] = useState('')
  const [incremento, setIncremento] = useState('')
  const [formError, setFormError] = useState<string | null>(null)

  const maestrasQuery = useQuery({
    queryKey: ['unidades-maestras'],
    queryFn: listarUnidadesMaestras,
    enabled: esAdmin,
  })
  const empresaQuery = useQuery({
    queryKey: ['unidades-empresa'],
    queryFn: listarUnidadesEmpresa,
  })

  const configuraciones = useMemo(() => {
    const mapa = new Map<string, UnidadMedidaEmpresa>()
    for (const c of empresaQuery.data ?? []) mapa.set(c.unidadMedidaId, c)
    return mapa
  }, [empresaQuery.data])

  const filas: FilaUnidad[] = useMemo(() => {
    const maestras: UnidadMedidaMaestra[] = maestrasQuery.data ?? []
    if (esAdmin && maestras.length > 0) {
      return maestras.map((m) => ({
        id: m.id,
        codigo: m.codigo,
        nombre: m.nombre,
        descripcion: m.descripcion,
        admiteDecimales: m.admiteDecimales,
        decimalesSugeridos: m.decimalesSugeridos,
        cantidadMinimaSugerida: m.cantidadMinimaSugerida,
        incrementoSugerido: m.incrementoSugerido,
        config: configuraciones.get(m.id),
      }))
    }
    return (empresaQuery.data ?? []).map((c) => ({
      id: c.unidadMedidaId,
      codigo: c.codigo,
      nombre: c.nombre,
      descripcion: c.descripcion,
      admiteDecimales: c.admiteDecimales,
      decimalesSugeridos: c.decimalesSugeridos,
      cantidadMinimaSugerida: c.cantidadMinimaSugerida,
      incrementoSugerido: c.incrementoSugerido,
      config: c,
    }))
  }, [esAdmin, maestrasQuery.data, empresaQuery.data, configuraciones])

  const invalidar = async () => {
    await queryClient.invalidateQueries({ queryKey: ['unidades-empresa'] })
    await queryClient.invalidateQueries({ queryKey: ['unidades-maestras'] })
    await queryClient.invalidateQueries({ queryKey: ['productos'] })
  }

  const abrirDrawer = (fila: FilaUnidad) => {
    setFormError(null)
    setDecimales(String(fila.config ? fila.config.decimales : fila.admiteDecimales ? fila.decimalesSugeridos : 0))
    setCantidadMinima(String(fila.config?.cantidadMinima ?? fila.cantidadMinimaSugerida))
    setIncremento(String(fila.config?.incremento ?? fila.incrementoSugerido))
    setDrawerUnidad(fila)
  }

  const guardarMutation = useMutation({
    mutationFn: () => {
      if (!drawerUnidad) throw new Error('Sin unidad seleccionada')
      return configurarUnidad(drawerUnidad.id, {
        decimales: Number(decimales),
        cantidadMinima: Number(cantidadMinima.replace(',', '.')),
        incremento: Number(incremento.replace(',', '.')),
      })
    },
    onSuccess: async () => {
      setDrawerUnidad(null)
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: 'Unidad de medida guardada',
        timer: 1600,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo guardar la unidad.')
    },
  })

  const estadoMutation = useMutation({
    mutationFn: (fila: FilaUnidad) => {
      const config = fila.config!
      return configurarUnidad(fila.id, {
        decimales: config.decimales,
        cantidadMinima: config.cantidadMinima,
        incremento: config.incremento,
        activo: !config.activo,
      })
    },
    onSuccess: async (_dato, fila) => {
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: fila.config?.activo ? 'Unidad desactivada' : 'Unidad reactivada',
        timer: 1600,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo actualizar la unidad',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const handleGuardar = (e: FormEvent) => {
    e.preventDefault()
    if (!drawerUnidad) return
    setFormError(null)

    const dec = Number(decimales)
    const min = Number(cantidadMinima.replace(',', '.'))
    const inc = Number(incremento.replace(',', '.'))

    if (!Number.isInteger(dec) || dec < 0 || dec > 3) {
      setFormError('Los decimales deben estar entre 0 y 3.')
      return
    }
    if (!drawerUnidad.admiteDecimales && dec !== 0) {
      setFormError('Esta unidad es entera y no admite decimales.')
      return
    }
    if (!Number.isFinite(min) || min <= 0) {
      setFormError('La cantidad mínima debe ser mayor que cero.')
      return
    }
    if (!Number.isFinite(inc) || inc <= 0) {
      setFormError('El incremento debe ser mayor que cero.')
      return
    }
    if (contarDecimales(min) > dec) {
      setFormError(`La cantidad mínima no puede tener más de ${dec} decimales.`)
      return
    }
    if (contarDecimales(inc) > dec) {
      setFormError(`El incremento no puede tener más de ${dec} decimales.`)
      return
    }
    guardarMutation.mutate()
  }

  const handleCambiarEstado = async (fila: FilaUnidad) => {
    if (!fila.config) return
    if (fila.config.activo) {
      const result = await Swal.fire({
        icon: 'warning',
        title: `¿Desactivar «${fila.nombre}» (${fila.codigo})?`,
        text: 'Si algún producto activo usa esta unidad, no se podrá desactivar. Podrás reactivarla después.',
        showCancelButton: true,
        confirmButtonText: 'Sí, desactivar',
        cancelButtonText: 'Cancelar',
        confirmButtonColor: '#dc2626',
        focusCancel: true,
      })
      if (!result.isConfirmed) return
    }
    estadoMutation.mutate(fila)
  }

  const cargando = empresaQuery.isLoading || (esAdmin && maestrasQuery.isLoading)
  const errorCarga = empresaQuery.isError || (esAdmin && maestrasQuery.isError)

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Unidades de medida</h1>
          <p className="mt-1 text-sm text-slate-500">
            Catálogo maestro con la configuración de tu empresa: decimales, cantidad mínima e incremento.
            {esAdmin ? '' : ' Solo lectura para tu rol.'}
          </p>
        </div>
      </div>

      {cargando && <p className="mt-6 text-sm text-slate-500">Cargando unidades de medida…</p>}
      {errorCarga && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {empresaQuery.error instanceof ApiError
            ? empresaQuery.error.message
            : maestrasQuery.error instanceof ApiError
              ? maestrasQuery.error.message
              : 'No se pudieron cargar las unidades de medida.'}
        </p>
      )}

      {!cargando && !errorCarga && (
        <div className="mt-4 overflow-x-auto rounded-lg border border-slate-200 bg-white">
          <table className="min-w-full text-sm">
            <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
              <tr>
                <th className="px-4 py-3 font-medium">Código</th>
                <th className="px-4 py-3 font-medium">Unidad y guía de uso</th>
                <th className="px-4 py-3 font-medium">Decimales</th>
                <th className="px-4 py-3 font-medium">Cantidad mínima</th>
                <th className="px-4 py-3 font-medium">Incremento</th>
                <th className="px-4 py-3 font-medium">Estado</th>
                {esAdmin && <th className="px-4 py-3 font-medium">Acciones</th>}
              </tr>
            </thead>
            <tbody>
              {filas.map((fila) => {
                const config = fila.config
                return (
                  <tr key={fila.id} className="border-b border-slate-100 last:border-0">
                    <td className="px-4 py-3 font-mono text-xs font-medium text-slate-900">
                      {fila.codigo}
                    </td>
                    <td className="px-4 py-3">
                      <span className="block font-medium text-slate-900">{fila.nombre}</span>
                      <span className="block max-w-md text-xs text-slate-500">{fila.descripcion}</span>
                      <span className="block text-xs text-slate-400">
                        {fila.admiteDecimales ? 'Admite decimales' : 'Unidad entera (sin decimales)'}
                        {' · '}Recomendado: {fila.admiteDecimales ? fila.decimalesSugeridos : 0} dec,
                        mín. {fila.cantidadMinimaSugerida}, inc. {fila.incrementoSugerido}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-slate-700">
                      {config ? config.decimales : <span className="text-slate-400">—</span>}
                    </td>
                    <td className="px-4 py-3 text-slate-700">
                      {config ? config.cantidadMinima : <span className="text-slate-400">—</span>}
                    </td>
                    <td className="px-4 py-3 text-slate-700">
                      {config ? config.incremento : <span className="text-slate-400">—</span>}
                    </td>
                    <td className="px-4 py-3">
                      {!config ? (
                        <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-600">
                          Sin configurar
                        </span>
                      ) : config.activo ? (
                        <span className="rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-700">
                          Activa
                        </span>
                      ) : (
                        <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-600">
                          Inactiva
                        </span>
                      )}
                    </td>
                    {esAdmin && (
                      <td className="px-4 py-3">
                        <div className="flex flex-wrap gap-2">
                          <button
                            type="button"
                            onClick={() => abrirDrawer(fila)}
                            className={btnSecundario}
                          >
                            {config ? 'Ajustar' : 'Configurar'}
                          </button>
                          {config && (
                            <button
                              type="button"
                              onClick={() => void handleCambiarEstado(fila)}
                              className={config.activo ? btnPeligro : btnSecundario}
                            >
                              {config.activo ? 'Desactivar' : 'Reactivar'}
                            </button>
                          )}
                        </div>
                      </td>
                    )}
                  </tr>
                )
              })}
              {filas.length === 0 && (
                <tr>
                  <td
                    colSpan={esAdmin ? 7 : 6}
                    className="px-4 py-6 text-center text-slate-500"
                  >
                    Tu empresa aún no tiene unidades de medida configuradas.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      <Drawer
        open={drawerUnidad !== null}
        title={
          drawerUnidad?.config
            ? `Configurar ${drawerUnidad.codigo}`
            : drawerUnidad
              ? `Configurar ${drawerUnidad.codigo}`
              : 'Unidad de medida'
        }
        onClose={() => setDrawerUnidad(null)}
      >
        {drawerUnidad && (
          <form onSubmit={handleGuardar} className="space-y-4" noValidate>
            {formError && (
              <p role="alert" className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
                {formError}
              </p>
            )}
            <div className="rounded-md border border-slate-200 bg-slate-50 p-3 text-sm">
              <p className="font-medium text-slate-900">
                {drawerUnidad.codigo} · {drawerUnidad.nombre}
              </p>
              <p className="mt-1 text-xs text-slate-500">{drawerUnidad.descripcion}</p>
              <p className="mt-1 text-xs text-slate-400">
                {drawerUnidad.admiteDecimales ? 'Admite decimales (máximo 3).' : 'Unidad entera: no admite decimales.'}
              </p>
            </div>

            <div>
              <SelectAutocomplete
                label="Decimales"
                hideLabel={false}
                options={OPCIONES_DECIMALES}
                value={drawerUnidad.admiteDecimales ? decimales : '0'}
                onChange={setDecimales}
                disabled={!drawerUnidad.admiteDecimales}
              />
              <p className="mt-1 text-xs text-slate-400">
                {drawerUnidad.admiteDecimales
                  ? 'Cantidad máxima de decimales permitidos para esta unidad (0 a 3).'
                  : 'Las unidades enteras siempre usan 0 decimales.'}
              </p>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div>
                <label htmlFor="unidad-minimo" className="block text-sm font-medium text-slate-700">
                  Cantidad mínima
                </label>
                <input
                  id="unidad-minimo"
                  type="number"
                  step="any"
                  min="0"
                  required
                  value={cantidadMinima}
                  onChange={(e) => setCantidadMinima(e.target.value)}
                  className={inputClass}
                />
              </div>
              <div>
                <label htmlFor="unidad-incremento" className="block text-sm font-medium text-slate-700">
                  Incremento
                </label>
                <input
                  id="unidad-incremento"
                  type="number"
                  step="any"
                  min="0"
                  required
                  value={incremento}
                  onChange={(e) => setIncremento(e.target.value)}
                  className={inputClass}
                />
              </div>
            </div>
            <p className="text-xs text-slate-400">
              Mínimo e incremento no pueden tener más decimales que los configurados arriba.
              Recomendado: mínimo {drawerUnidad.cantidadMinimaSugerida}, incremento {drawerUnidad.incrementoSugerido}.
            </p>

            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setDrawerUnidad(null)}
                className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                Cancelar
              </button>
              <button type="submit" disabled={guardarMutation.isPending} className={btnPrimario}>
                {guardarMutation.isPending ? 'Guardando…' : 'Guardar configuración'}
              </button>
            </div>
          </form>
        )}
      </Drawer>
    </section>
  )
}
