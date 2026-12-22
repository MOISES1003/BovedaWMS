import { useMemo, useState, type FormEvent } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Navigate, useNavigate } from 'react-router-dom'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  listarUnidadesMaestras,
  type UnidadMedidaMaestra,
} from '../../catalogo/api.ts'

const inputClass =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:opacity-60'

interface ConfigUnidadForm {
  decimales: string
  cantidadMinima: string
  incremento: string
}

const OPCIONES_DECIMALES = ['0', '1', '2', '3'].map((d) => ({
  value: d,
  label: d === '0' ? '0 (sin decimales)' : `${d} decimal${d === '1' ? '' : 'es'}`,
}))

function contarDecimales(valor: number): number {
  if (!Number.isFinite(valor)) return 0
  const texto = String(valor)
  if (texto.includes('e-')) {
    return Number(texto.split('e-')[1] ?? 0)
  }
  const partes = texto.split('.')
  return partes[1]?.replace(/0+$/, '').length ?? 0
}

function configInicial(unidad: UnidadMedidaMaestra): ConfigUnidadForm {
  return {
    decimales: String(unidad.admiteDecimales ? unidad.decimalesSugeridos : 0),
    cantidadMinima: String(unidad.cantidadMinimaSugerida),
    incremento: String(unidad.incrementoSugerido),
  }
}

/**
 * Onboarding del Administrador (ADR-0006 / ADR-0009): registra la empresa y
 * selecciona obligatoriamente las unidades de medida que usará, partiendo
 * de los valores recomendados del catálogo maestro y permitiendo ajustarlos.
 */
export function OnboardingEmpresaPage() {
  const { user, crearEmpresa } = useAuth()
  const navigate = useNavigate()

  const [nombre, setNombre] = useState('')
  const [ruc, setRuc] = useState('')
  const [direccion, setDireccion] = useState('')
  const [telefono, setTelefono] = useState('')
  const [email, setEmail] = useState('')
  const [seleccionadas, setSeleccionadas] = useState<Record<string, ConfigUnidadForm>>({})
  const [error, setError] = useState<string | null>(null)
  const [errorUnidades, setErrorUnidades] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  const maestrasQuery = useQuery({
    queryKey: ['unidades-maestras'],
    queryFn: listarUnidadesMaestras,
    enabled: Boolean(user && user.empresaPendiente),
  })
  const maestras = useMemo(() => maestrasQuery.data ?? [], [maestrasQuery.data])

  if (!user) return <Navigate to="/login" replace />
  if (!user.empresaPendiente) return <Navigate to="/" replace />

  const alternarUnidad = (unidad: UnidadMedidaMaestra, marcada: boolean) => {
    setErrorUnidades(null)
    setSeleccionadas((prev) => {
      const copia = { ...prev }
      if (marcada) copia[unidad.id] = prev[unidad.id] ?? configInicial(unidad)
      else delete copia[unidad.id]
      return copia
    })
  }

  const cambiarConfig = (unidadId: string, campo: keyof ConfigUnidadForm, valor: string) => {
    setSeleccionadas((prev) => {
      const actual = prev[unidadId]
      if (!actual) return prev
      return { ...prev, [unidadId]: { ...actual, [campo]: valor } }
    })
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setErrorUnidades(null)

    if (!/^\d{11}$/.test(ruc.trim())) {
      setError('El RUC debe tener exactamente 11 dígitos.')
      return
    }

    const idsSeleccionados = maestras.filter((u) => seleccionadas[u.id])
    if (idsSeleccionados.length === 0) {
      setErrorUnidades('Selecciona al menos una unidad de medida que usará tu empresa.')
      return
    }

    const unidadesMedida = []
    for (const unidad of idsSeleccionados) {
      const config = seleccionadas[unidad.id]
      const decimales = Number(config.decimales)
      const cantidadMinima = Number(config.cantidadMinima.replace(',', '.'))
      const incremento = Number(config.incremento.replace(',', '.'))

      if (!Number.isInteger(decimales) || decimales < 0 || decimales > 3) {
        setErrorUnidades(`«${unidad.nombre}»: los decimales deben estar entre 0 y 3.`)
        return
      }
      if (!unidad.admiteDecimales && decimales !== 0) {
        setErrorUnidades(`«${unidad.nombre}» es una unidad entera y no admite decimales.`)
        return
      }
      if (!Number.isFinite(cantidadMinima) || cantidadMinima <= 0) {
        setErrorUnidades(`«${unidad.nombre}»: la cantidad mínima debe ser mayor que cero.`)
        return
      }
      if (!Number.isFinite(incremento) || incremento <= 0) {
        setErrorUnidades(`«${unidad.nombre}»: el incremento debe ser mayor que cero.`)
        return
      }
      if (contarDecimales(cantidadMinima) > decimales) {
        setErrorUnidades(
          `«${unidad.nombre}»: la cantidad mínima no puede tener más de ${decimales} decimales.`,
        )
        return
      }
      if (contarDecimales(incremento) > decimales) {
        setErrorUnidades(
          `«${unidad.nombre}»: el incremento no puede tener más de ${decimales} decimales.`,
        )
        return
      }

      unidadesMedida.push({ unidadMedidaId: unidad.id, decimales, cantidadMinima, incremento })
    }

    setLoading(true)
    try {
      await crearEmpresa({
        nombre: nombre.trim(),
        ruc: ruc.trim(),
        direccion: direccion.trim(),
        telefono: telefono.trim() || null,
        email: email.trim() || null,
        unidadesMedida,
      })
      navigate('/', { replace: true })
    } catch (err) {
      setError(
        err instanceof ApiError ? err.message : 'No se pudo registrar la empresa.',
      )
    } finally {
      setLoading(false)
    }
  }

  return (
    <main className="flex min-h-screen items-center justify-center px-4 py-10">
      <section className="w-full max-w-2xl rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
        <h1 className="text-xl font-semibold text-slate-900">Registra tu empresa</h1>
        <p className="mt-1 text-sm text-slate-500">
          Tu cuenta es la del Administrador. Antes de entrar al panel necesitamos
          los datos de la empresa y las unidades de medida que vas a usar.
        </p>

        {error && (
          <p
            role="alert"
            className="mt-4 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700"
          >
            {error}
          </p>
        )}

        <form onSubmit={handleSubmit} className="mt-5 space-y-4">
          <div>
            <label htmlFor="empresa-nombre" className="block text-sm font-medium text-slate-700">
              Razón social
            </label>
            <input
              id="empresa-nombre"
              type="text"
              required
              maxLength={200}
              value={nombre}
              disabled={loading}
              onChange={(e) => setNombre(e.target.value)}
              className={inputClass}
              placeholder="Nombre de la empresa"
            />
          </div>

          <div className="grid gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="empresa-ruc" className="block text-sm font-medium text-slate-700">
                RUC
              </label>
              <input
                id="empresa-ruc"
                type="text"
                required
                inputMode="numeric"
                maxLength={11}
                value={ruc}
                disabled={loading}
                onChange={(e) => setRuc(e.target.value.replace(/\D/g, ''))}
                className={inputClass}
                placeholder="20123456789"
              />
              <p className="mt-1 text-xs text-slate-400">11 dígitos, sin guiones.</p>
            </div>
            <div>
              <label htmlFor="empresa-telefono" className="block text-sm font-medium text-slate-700">
                Teléfono <span className="font-normal text-slate-400">(opcional)</span>
              </label>
              <input
                id="empresa-telefono"
                type="tel"
                maxLength={30}
                value={telefono}
                disabled={loading}
                onChange={(e) => setTelefono(e.target.value)}
                className={inputClass}
              />
            </div>
          </div>

          <div>
            <label htmlFor="empresa-direccion" className="block text-sm font-medium text-slate-700">
              Dirección
            </label>
            <input
              id="empresa-direccion"
              type="text"
              required
              maxLength={300}
              value={direccion}
              disabled={loading}
              onChange={(e) => setDireccion(e.target.value)}
              className={inputClass}
              placeholder="Calle, número, distrito, ciudad"
            />
          </div>

          <div>
            <label htmlFor="empresa-email" className="block text-sm font-medium text-slate-700">
              Correo de contacto <span className="font-normal text-slate-400">(opcional)</span>
            </label>
            <input
              id="empresa-email"
              type="email"
              maxLength={200}
              value={email}
              disabled={loading}
              onChange={(e) => setEmail(e.target.value)}
              className={inputClass}
              placeholder="contacto@empresa.com"
            />
          </div>

          <div className="rounded-lg border border-slate-200 bg-slate-50 p-4">
            <h2 className="text-sm font-semibold text-slate-900">Unidades de medida</h2>
            <p className="mt-0.5 text-xs text-slate-500">
              Elige las unidades que usará tu empresa y ajusta su configuración inicial.
              Los valores mostrados son recomendaciones editables.
            </p>

            {maestrasQuery.isLoading && (
              <p className="mt-3 text-sm text-slate-500">Cargando catálogo maestro…</p>
            )}
            {maestrasQuery.isError && (
              <p className="mt-3 text-sm text-red-700">
                No se pudo cargar el catálogo de unidades de medida.
              </p>
            )}

            <div className="mt-3 space-y-2">
              {maestras.map((unidad) => {
                const activa = Boolean(seleccionadas[unidad.id])
                const config = seleccionadas[unidad.id]
                return (
                  <div
                    key={unidad.id}
                    className="rounded-md border border-slate-200 bg-white p-3"
                  >
                    <label className="flex items-start gap-2 text-sm text-slate-800">
                      <input
                        type="checkbox"
                        checked={activa}
                        disabled={loading}
                        onChange={(e) => alternarUnidad(unidad, e.target.checked)}
                        className="mt-0.5 h-4 w-4 rounded border-slate-300 accent-indigo-600"
                      />
                      <span>
                        <span className="font-medium text-slate-900">
                          {unidad.codigo} · {unidad.nombre}
                        </span>
                        <span className="block text-xs text-slate-500">{unidad.descripcion}</span>
                        <span className="block text-xs text-slate-400">
                          Recomendado: {unidad.admiteDecimales ? `${unidad.decimalesSugeridos} decimales` : 'sin decimales'},
                          mín. {unidad.cantidadMinimaSugerida}, inc. {unidad.incrementoSugerido}
                        </span>
                      </span>
                    </label>

                    {activa && config && (
                      <div className="mt-3 grid gap-3 sm:grid-cols-3">
                        <div>
                          <span className="block text-xs font-medium text-slate-600">Decimales</span>
                          <SelectAutocomplete
                            label="Decimales"
                            hideLabel
                            compact
                            options={OPCIONES_DECIMALES}
                            value={unidad.admiteDecimales ? config.decimales : '0'}
                            onChange={(valor) => cambiarConfig(unidad.id, 'decimales', valor)}
                            disabled={loading || !unidad.admiteDecimales}
                          />
                        </div>
                        <div>
                          <label
                            htmlFor={`onboarding-min-${unidad.id}`}
                            className="block text-xs font-medium text-slate-600"
                          >
                            Cantidad mínima
                          </label>
                          <input
                            id={`onboarding-min-${unidad.id}`}
                            type="number"
                            step="any"
                            min="0"
                            value={config.cantidadMinima}
                            disabled={loading}
                            onChange={(e) =>
                              cambiarConfig(unidad.id, 'cantidadMinima', e.target.value)
                            }
                            className={inputClass}
                          />
                        </div>
                        <div>
                          <label
                            htmlFor={`onboarding-inc-${unidad.id}`}
                            className="block text-xs font-medium text-slate-600"
                          >
                            Incremento
                          </label>
                          <input
                            id={`onboarding-inc-${unidad.id}`}
                            type="number"
                            step="any"
                            min="0"
                            value={config.incremento}
                            disabled={loading}
                            onChange={(e) =>
                              cambiarConfig(unidad.id, 'incremento', e.target.value)
                            }
                            className={inputClass}
                          />
                        </div>
                      </div>
                    )}
                  </div>
                )
              })}
            </div>

            {errorUnidades && (
              <p role="alert" className="mt-3 text-xs font-medium text-red-700">
                {errorUnidades}
              </p>
            )}
          </div>

          <button
            type="submit"
            disabled={loading || maestrasQuery.isLoading}
            className="w-full rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
          >
            {loading ? 'Registrando…' : 'Registrar empresa y continuar'}
          </button>
        </form>
      </section>
    </main>
  )
}
