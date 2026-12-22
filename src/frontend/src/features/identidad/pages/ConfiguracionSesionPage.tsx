import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { ApiError } from '../../../lib/api.ts'
import { configurarSesion, obtenerEmpresaActual } from '../../almacen/api.ts'

const MINUTOS_MIN = 5
const MINUTOS_MAX = 1440

/**
 * Configuración de sesión de la empresa (ADR-0007): solo Administrador.
 * Define cuántos minutos de inactividad cierran la sesión de todos los
 * usuarios de la empresa.
 */
export function ConfiguracionSesionPage() {
  const queryClient = useQueryClient()
  const empresaQuery = useQuery({
    queryKey: ['empresa-actual'],
    queryFn: obtenerEmpresaActual,
  })

  const [minutos, setMinutos] = useState('')
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (empresaQuery.data) {
      setMinutos(String(empresaQuery.data.minutosInactividadSesion))
    }
  }, [empresaQuery.data])

  const guardarMutation = useMutation({
    mutationFn: (valor: number) => configurarSesion(valor),
    onSuccess: async (empresa) => {
      setError(null)
      queryClient.setQueryData(['empresa-actual'], empresa)
      await Swal.fire({
        icon: 'success',
        title: 'Tiempo de sesión actualizado',
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setError(
        err instanceof ApiError
          ? err.message
          : 'No se pudo guardar la configuración de sesión.',
      )
    },
  })

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault()
    const valor = Number(minutos)
    if (!Number.isInteger(valor) || valor < MINUTOS_MIN || valor > MINUTOS_MAX) {
      setError(`Escribe un número entero entre ${MINUTOS_MIN} y ${MINUTOS_MAX} minutos.`)
      return
    }
    setError(null)
    guardarMutation.mutate(valor)
  }

  return (
    <section className="mx-auto max-w-xl">
      <h1 className="text-2xl font-semibold text-slate-900">Configuración de sesión</h1>
      <p className="mt-1 text-sm text-slate-500">
        Controla cuánto puede estar inactivo un usuario antes de que el sistema
        cierre su sesión y le pida iniciar sesión de nuevo.
      </p>

      {empresaQuery.isLoading && (
        <p className="mt-6 text-sm text-slate-500">Cargando configuración…</p>
      )}

      {empresaQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {empresaQuery.error instanceof ApiError
            ? empresaQuery.error.message
            : 'No se pudo cargar la configuración.'}
        </p>
      )}

      {empresaQuery.data && (
        <form
          onSubmit={handleSubmit}
          className="mt-5 space-y-4 rounded-xl border border-slate-200 bg-white p-6 shadow-sm"
        >
          {error && (
            <p
              role="alert"
              className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700"
            >
              {error}
            </p>
          )}

          <div>
            <label
              htmlFor="minutos-inactividad"
              className="block text-sm font-medium text-slate-700"
            >
              Tiempo de inactividad (minutos)
            </label>
            <input
              id="minutos-inactividad"
              type="number"
              inputMode="numeric"
              min={MINUTOS_MIN}
              max={MINUTOS_MAX}
              step={1}
              required
              value={minutos}
              disabled={guardarMutation.isPending}
              onChange={(e) => setMinutos(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:opacity-60"
            />
            <p className="mt-1 text-xs text-slate-400">
              Entre {MINUTOS_MIN} y {MINUTOS_MAX} minutos (24 h). Mientras el usuario
              interactúa con el sistema, su sesión se renueva automáticamente.
            </p>
          </div>

          <div className="rounded-md border border-slate-200 bg-slate-50 px-3 py-2 text-xs text-slate-500">
            Aplica a todas las cuentas de la empresa. Si un usuario está inactivo
            ese tiempo, su próxima petición responde «sesión expirada» y vuelve al
            inicio de sesión.
          </div>

          <div className="flex justify-end">
            <button
              type="submit"
              disabled={guardarMutation.isPending}
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
            >
              {guardarMutation.isPending ? 'Guardando…' : 'Guardar cambios'}
            </button>
          </div>
        </form>
      )}
    </section>
  )
}
