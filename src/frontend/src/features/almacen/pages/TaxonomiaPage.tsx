import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { Drawer } from '../../../components/ui/Drawer.tsx'
import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  asignarPuntoAZona,
  crearTaxonomiaPunto,
  crearTaxonomiaZona,
  editarTaxonomiaPunto,
  editarTaxonomiaZona,
  obtenerEstructura,
  obtenerTaxonomia,
  quitarPuntoDeZona,
  type TaxonomiaPunto,
  type TaxonomiaZona,
} from '../api.ts'

type Seleccion =
  | { tipo: 'empresa' }
  | { tipo: 'zona'; id: string }
  | { tipo: 'punto'; id: string }

type DrawerState =
  | { modo: 'crearZona' }
  | { modo: 'editarZona'; zona: TaxonomiaZona }
  | { modo: 'crearPunto' }
  | { modo: 'editarPunto'; punto: TaxonomiaPunto }
  | null

const inputClass =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500'
const btnPrimario =
  'rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60'
const btnSecundario =
  'rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50'
const btnPeligro =
  'rounded-md border border-red-300 px-3 py-1.5 text-xs font-medium text-red-700 hover:bg-red-50'

function BadgeActivo({ activo }: { activo: boolean }) {
  return activo ? (
    <span className="rounded-full bg-green-100 px-2 py-0.5 text-[11px] font-medium text-green-700">
      Activo
    </span>
  ) : (
    <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[11px] font-medium text-slate-600">
      Inactivo
    </span>
  )
}

/**
 * Taxonomía lógica de la empresa (enmienda spec-002 2026-12-22): árbol
 * empresa → zonas → puntos asignados; altas/ediciones en drawer lateral,
 * asignación de puntos y baja lógica con SweetAlert. Administrador edita,
 * el resto de roles internos solo consulta.
 */
export function TaxonomiaPage() {
  const { user } = useAuth()
  const esAdmin = user?.roles.includes('Administrador') ?? false
  const queryClient = useQueryClient()

  const [seleccion, setSeleccion] = useState<Seleccion>({ tipo: 'empresa' })
  const [drawer, setDrawer] = useState<DrawerState>(null)
  const [nombre, setNombre] = useState('')
  const [codigo, setCodigo] = useState('')
  const [activo, setActivo] = useState(true)
  const [formError, setFormError] = useState<string | null>(null)
  const [puntoAAsignar, setPuntoAAsignar] = useState('')

  const taxonomiaQuery = useQuery({
    queryKey: ['taxonomia'],
    queryFn: obtenerTaxonomia,
  })
  const estructuraQuery = useQuery({
    queryKey: ['estructura'],
    queryFn: obtenerEstructura,
  })
  const taxonomia = taxonomiaQuery.data
  const nombreEmpresa = estructuraQuery.data?.empresa.nombre

  useEffect(() => {
    setPuntoAAsignar('')
  }, [seleccion])

  const invalidar = async () => {
    await queryClient.invalidateQueries({ queryKey: ['taxonomia'] })
    await queryClient.invalidateQueries({ queryKey: ['estructura'] })
  }

  const abrirDrawer = (estado: DrawerState) => {
    setFormError(null)
    setNombre('')
    setCodigo('')
    setActivo(true)
    if (estado?.modo === 'editarZona') {
      setNombre(estado.zona.nombre)
      setActivo(estado.zona.activo)
    }
    if (estado?.modo === 'editarPunto') {
      setCodigo(estado.punto.codigo)
      setNombre(estado.punto.nombre ?? '')
      setActivo(estado.punto.activo)
    }
    setDrawer(estado)
  }

  const guardarMutation = useMutation({
    mutationFn: async (): Promise<unknown> => {
      if (!drawer) throw new Error('Sin formulario abierto')
      if (drawer.modo === 'crearZona') return crearTaxonomiaZona(nombre)
      if (drawer.modo === 'editarZona') {
        return editarTaxonomiaZona(drawer.zona.id, { nombre, activo })
      }
      const nombrePunto = nombre.trim() || null
      if (drawer.modo === 'crearPunto') {
        return crearTaxonomiaPunto({ codigo, nombre: nombrePunto })
      }
      return editarTaxonomiaPunto(drawer.punto.id, { codigo, nombre: nombrePunto, activo })
    },
    onSuccess: async () => {
      setDrawer(null)
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: 'Taxonomía actualizada',
        timer: 1600,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo guardar.')
    },
  })

  const accionMutation = useMutation({
    mutationFn: async (accion: () => Promise<unknown>) => accion(),
    onSuccess: async () => {
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: 'Taxonomía actualizada',
        timer: 1600,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo completar la acción',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const handleGuardar = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    if (!drawer) return
    if ((drawer.modo === 'crearPunto' || drawer.modo === 'editarPunto') && !codigo.trim()) {
      setFormError('Falta el código del punto.')
      return
    }
    if ((drawer.modo === 'crearZona' || drawer.modo === 'editarZona') && !nombre.trim()) {
      setFormError('Falta el nombre de la zona.')
      return
    }
    guardarMutation.mutate()
  }

  const handleAlternarZona = async (zona: TaxonomiaZona) => {
    if (zona.activo) {
      const result = await Swal.fire({
        icon: 'warning',
        title: `¿Desactivar la zona «${zona.nombre}»?`,
        text: 'Queda en baja lógica: la estructura física existente conserva la referencia, pero las altas nuevas ya no podrán elegirla.',
        showCancelButton: true,
        confirmButtonText: 'Sí, desactivar',
        cancelButtonText: 'Cancelar',
        confirmButtonColor: '#dc2626',
        focusCancel: true,
      })
      if (!result.isConfirmed) return
    }
    accionMutation.mutate(() =>
      editarTaxonomiaZona(zona.id, { nombre: zona.nombre, activo: !zona.activo }),
    )
  }

  const handleAlternarPunto = async (punto: TaxonomiaPunto) => {
    if (punto.activo) {
      const result = await Swal.fire({
        icon: 'warning',
        title: `¿Desactivar el punto ${punto.codigo}?`,
        text: 'Queda en baja lógica: los puntos físicos existentes conservan la referencia, pero las altas nuevas ya no podrán elegirlo.',
        showCancelButton: true,
        confirmButtonText: 'Sí, desactivar',
        cancelButtonText: 'Cancelar',
        confirmButtonColor: '#dc2626',
        focusCancel: true,
      })
      if (!result.isConfirmed) return
    }
    accionMutation.mutate(() =>
      editarTaxonomiaPunto(punto.id, {
        codigo: punto.codigo,
        nombre: punto.nombre,
        activo: !punto.activo,
      }),
    )
  }

  const handleAsignar = () => {
    if (!taxonomia || seleccion.tipo !== 'zona' || !puntoAAsignar) return
    accionMutation.mutate(() => asignarPuntoAZona(seleccion.id, puntoAAsignar))
  }

  const handleQuitar = async (zona: TaxonomiaZona, punto: TaxonomiaPunto) => {
    const result = await Swal.fire({
      icon: 'warning',
      title: '¿Quitar esta asignación?',
      text: `El punto ${punto.codigo} dejará de pertenecer a «${zona.nombre}». Si algún almacén usa esa combinación, el sistema lo impedirá.`,
      showCancelButton: true,
      confirmButtonText: 'Sí, quitar',
      cancelButtonText: 'Cancelar',
      confirmButtonColor: '#dc2626',
      focusCancel: true,
    })
    if (!result.isConfirmed) return
    accionMutation.mutate(() => quitarPuntoDeZona(zona.id, punto.id))
  }

  const zonaSeleccionada =
    taxonomia && seleccion.tipo === 'zona'
      ? taxonomia.zonas.find((z) => z.id === seleccion.id)
      : undefined
  const puntoSeleccionado =
    taxonomia && seleccion.tipo === 'punto'
      ? taxonomia.puntos.find((p) => p.id === seleccion.id)
      : undefined

  const puntosDisponibles = zonaSeleccionada && taxonomia
    ? taxonomia.puntos.filter(
        (p) =>
          p.activo &&
          !zonaSeleccionada.puntos.some((asignado) => asignado.id === p.id),
      )
    : []
  const opcionesPuntosDisponibles = puntosDisponibles.map((p) => ({
    value: p.id,
    label: p.nombre ? `${p.codigo} · ${p.nombre}` : p.codigo,
  }))

  const zonasDePunto = puntoSeleccionado && taxonomia
    ? taxonomia.zonas.filter((z) => z.puntos.some((p) => p.id === puntoSeleccionado.id))
    : []

  const claseNodo = (esActual: boolean) =>
    `flex w-full items-center justify-between gap-2 rounded-md px-2.5 py-1.5 text-left text-sm ${
      esActual
        ? 'bg-indigo-50 font-medium text-indigo-900 ring-1 ring-indigo-200'
        : 'text-slate-700 hover:bg-slate-50'
    }`

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Taxonomía</h1>
          <p className="mt-1 text-sm text-slate-500">
            Zonas y puntos de almacenaje de la empresa; los almacenes los eligen desde aquí.
            {esAdmin ? '' : ' Solo lectura para tu rol.'}
          </p>
        </div>
        {esAdmin && (
          <div className="flex flex-wrap gap-2">
            <button type="button" onClick={() => abrirDrawer({ modo: 'crearPunto' })} className={btnSecundario}>
              Nuevo punto
            </button>
            <button type="button" onClick={() => abrirDrawer({ modo: 'crearZona' })} className={btnPrimario}>
              Nueva zona
            </button>
          </div>
        )}
      </div>

      {taxonomiaQuery.isLoading && <p className="mt-6 text-sm text-slate-500">Cargando…</p>}
      {taxonomiaQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {taxonomiaQuery.error instanceof ApiError
            ? taxonomiaQuery.error.message
            : 'No se pudo cargar la taxonomía.'}
        </p>
      )}

      {taxonomia && (
        <div className="mt-5 grid gap-4 lg:grid-cols-[22rem_1fr]">
          {/* Árbol empresa → zonas → puntos asignados */}
          <div className="rounded-lg border border-slate-200 bg-white p-3">
            <button
              type="button"
              onClick={() => setSeleccion({ tipo: 'empresa' })}
              className={`${claseNodo(seleccion.tipo === 'empresa')} mb-1 font-semibold`}
            >
              <span>{nombreEmpresa ?? 'Empresa'}</span>
              <span className="text-[11px] font-normal text-slate-400">Taxonomía</span>
            </button>
            <ul className="space-y-1 border-l border-slate-200 pl-3">
              {taxonomia.zonas.map((zona) => (
                <li key={zona.id}>
                  <button
                    type="button"
                    onClick={() => setSeleccion({ tipo: 'zona', id: zona.id })}
                    className={claseNodo(seleccion.tipo === 'zona' && seleccion.id === zona.id)}
                  >
                    <span>{zona.nombre}</span>
                    <BadgeActivo activo={zona.activo} />
                  </button>
                  <ul className="mt-1 ml-3 space-y-1 border-l border-slate-200 pl-3">
                    {zona.puntos.map((punto) => (
                      <li key={punto.id}>
                        <button
                          type="button"
                          onClick={() => setSeleccion({ tipo: 'punto', id: punto.id })}
                          className={claseNodo(
                            seleccion.tipo === 'punto' && seleccion.id === punto.id,
                          )}
                        >
                          <span className="font-mono text-xs">{punto.codigo}</span>
                          <BadgeActivo activo={punto.activo} />
                        </button>
                      </li>
                    ))}
                    {zona.puntos.length === 0 && (
                      <li className="px-2 py-1 text-xs text-slate-400">Sin puntos asignados</li>
                    )}
                  </ul>
                </li>
              ))}
              {taxonomia.zonas.length === 0 && (
                <li className="px-2 py-1 text-xs text-slate-400">Sin zonas de taxonomía</li>
              )}
            </ul>
          </div>

          {/* Detalle */}
          <div className="h-fit rounded-lg border border-slate-200 bg-white p-5">
            {seleccion.tipo === 'empresa' && (
              <>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="text-lg font-semibold text-slate-900">
                      Catálogo de la empresa
                    </h2>
                    <p className="mt-1 text-sm text-slate-500">
                      {taxonomia.zonas.length} zona(s) · {taxonomia.puntos.length} punto(s)
                    </p>
                  </div>
                </div>
                <p className="mt-3 text-sm text-slate-600">
                  Selecciona una zona en el árbol para asignarle puntos, o un punto para ver sus zonas.
                </p>

                <div className="mt-5">
                  <h3 className="text-sm font-semibold text-slate-900">Todos los puntos</h3>
                  <div className="mt-2 overflow-x-auto rounded-lg border border-slate-200">
                    <table className="min-w-full text-sm">
                      <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
                        <tr>
                          <th className="px-3 py-2 font-medium">Código</th>
                          <th className="px-3 py-2 font-medium">Nombre</th>
                          <th className="px-3 py-2 font-medium">Estado</th>
                          {esAdmin && <th className="px-3 py-2 font-medium">Acciones</th>}
                        </tr>
                      </thead>
                      <tbody>
                        {taxonomia.puntos.map((punto) => (
                          <tr key={punto.id} className="border-b border-slate-100 last:border-0">
                            <td className="px-3 py-2 font-mono text-xs font-medium text-slate-900">
                              {punto.codigo}
                            </td>
                            <td className="px-3 py-2 text-slate-700">{punto.nombre ?? '—'}</td>
                            <td className="px-3 py-2">
                              <BadgeActivo activo={punto.activo} />
                            </td>
                            {esAdmin && (
                              <td className="px-3 py-2">
                                <div className="flex flex-wrap gap-2">
                                  <button
                                    type="button"
                                    onClick={() => abrirDrawer({ modo: 'editarPunto', punto })}
                                    className={btnSecundario}
                                  >
                                    Editar
                                  </button>
                                  <button
                                    type="button"
                                    onClick={() => void handleAlternarPunto(punto)}
                                    className={punto.activo ? btnPeligro : btnSecundario}
                                  >
                                    {punto.activo ? 'Desactivar' : 'Reactivar'}
                                  </button>
                                </div>
                              </td>
                            )}
                          </tr>
                        ))}
                        {taxonomia.puntos.length === 0 && (
                          <tr>
                            <td
                              colSpan={esAdmin ? 4 : 3}
                              className="px-3 py-5 text-center text-sm text-slate-500"
                            >
                              Aún no hay puntos de taxonomía.
                            </td>
                          </tr>
                        )}
                      </tbody>
                    </table>
                  </div>
                </div>
              </>
            )}

            {seleccion.tipo === 'zona' && zonaSeleccionada && (
              <>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="text-lg font-semibold text-slate-900">
                      {zonaSeleccionada.nombre}
                    </h2>
                    <p className="mt-1 text-sm text-slate-500">Zona de taxonomía</p>
                  </div>
                  <BadgeActivo activo={zonaSeleccionada.activo} />
                </div>

                {esAdmin && (
                  <div className="mt-4 flex flex-wrap gap-2">
                    <button
                      type="button"
                      onClick={() => abrirDrawer({ modo: 'editarZona', zona: zonaSeleccionada })}
                      className={btnSecundario}
                    >
                      Editar
                    </button>
                    <button
                      type="button"
                      onClick={() => void handleAlternarZona(zonaSeleccionada)}
                      className={zonaSeleccionada.activo ? btnPeligro : btnSecundario}
                    >
                      {zonaSeleccionada.activo ? 'Desactivar' : 'Reactivar'}
                    </button>
                  </div>
                )}

                <div className="mt-6">
                  <h3 className="text-sm font-semibold text-slate-900">
                    Puntos asignados ({zonaSeleccionada.puntos.length})
                  </h3>

                  {esAdmin && (
                    <div className="mt-3 rounded-md border border-slate-200 bg-slate-50 p-3">
                      <div className="flex flex-wrap items-end gap-2">
                        <div className="min-w-56 flex-1">
                          <SelectAutocomplete
                            label="Asignar punto a esta zona"
                            placeholder="Buscar punto por código o nombre…"
                            options={opcionesPuntosDisponibles}
                            value={puntoAAsignar}
                            onChange={setPuntoAAsignar}
                            allowClear
                            disabled={puntosDisponibles.length === 0}
                            emptyText="No hay puntos activos disponibles para asignar"
                          />
                        </div>
                        <button
                          type="button"
                          onClick={handleAsignar}
                          disabled={!puntoAAsignar || accionMutation.isPending}
                          className={btnPrimario}
                        >
                          Asignar
                        </button>
                      </div>
                      {puntosDisponibles.length === 0 && (
                        <p className="mt-2 text-xs text-slate-500">
                          Todos los puntos activos ya están asignados o no hay puntos activos.
                          Puedes crear uno nuevo con «Nuevo punto».
                        </p>
                      )}
                    </div>
                  )}

                  <ul className="mt-3 divide-y divide-slate-100 rounded-md border border-slate-200">
                    {zonaSeleccionada.puntos.map((punto) => (
                      <li
                        key={punto.id}
                        className="flex flex-wrap items-center justify-between gap-2 px-3 py-2 text-sm"
                      >
                        <button
                          type="button"
                          onClick={() => setSeleccion({ tipo: 'punto', id: punto.id })}
                          className="text-left hover:underline"
                        >
                          <span className="font-mono text-xs font-medium text-slate-900">
                            {punto.codigo}
                          </span>
                          {punto.nombre && (
                            <span className="ml-2 text-slate-600">{punto.nombre}</span>
                          )}
                        </button>
                        <span className="flex items-center gap-2">
                          <BadgeActivo activo={punto.activo} />
                          {esAdmin && (
                            <button
                              type="button"
                              onClick={() => void handleQuitar(zonaSeleccionada, punto)}
                              className={btnPeligro}
                            >
                              Quitar
                            </button>
                          )}
                        </span>
                      </li>
                    ))}
                    {zonaSeleccionada.puntos.length === 0 && (
                      <li className="px-3 py-5 text-center text-sm text-slate-500">
                        Esta zona aún no tiene puntos asignados.
                      </li>
                    )}
                  </ul>
                </div>
              </>
            )}

            {seleccion.tipo === 'punto' && puntoSeleccionado && (
              <>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="font-mono text-lg font-semibold text-slate-900">
                      {puntoSeleccionado.codigo}
                    </h2>
                    <p className="mt-1 text-sm text-slate-500">
                      {puntoSeleccionado.nombre ?? 'Punto de taxonomía sin nombre'}
                    </p>
                  </div>
                  <BadgeActivo activo={puntoSeleccionado.activo} />
                </div>

                {esAdmin && (
                  <div className="mt-4 flex flex-wrap gap-2">
                    <button
                      type="button"
                      onClick={() => abrirDrawer({ modo: 'editarPunto', punto: puntoSeleccionado })}
                      className={btnSecundario}
                    >
                      Editar
                    </button>
                    <button
                      type="button"
                      onClick={() => void handleAlternarPunto(puntoSeleccionado)}
                      className={puntoSeleccionado.activo ? btnPeligro : btnSecundario}
                    >
                      {puntoSeleccionado.activo ? 'Desactivar' : 'Reactivar'}
                    </button>
                  </div>
                )}

                <div className="mt-6">
                  <h3 className="text-sm font-semibold text-slate-900">
                    Pertenece a {zonasDePunto.length} zona(s)
                  </h3>
                  {zonasDePunto.length === 0 ? (
                    <p className="mt-2 text-sm text-slate-500">
                      Este punto no está asignado a ninguna zona de taxonomía. Asígnalo desde
                      la zona correspondiente.
                    </p>
                  ) : (
                    <ul className="mt-2 flex flex-wrap gap-2">
                      {zonasDePunto.map((zona) => (
                        <li key={zona.id}>
                          <button
                            type="button"
                            onClick={() => setSeleccion({ tipo: 'zona', id: zona.id })}
                            className="rounded-full border border-indigo-200 bg-indigo-50 px-3 py-1 text-xs font-medium text-indigo-800 hover:bg-indigo-100"
                          >
                            {zona.nombre}
                          </button>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              </>
            )}
          </div>
        </div>
      )}

      <Drawer
        open={drawer !== null}
        title={
          drawer?.modo === 'crearZona'
            ? 'Nueva zona de taxonomía'
            : drawer?.modo === 'editarZona'
              ? 'Editar zona de taxonomía'
              : drawer?.modo === 'crearPunto'
                ? 'Nuevo punto de taxonomía'
                : 'Editar punto de taxonomía'
        }
        onClose={() => setDrawer(null)}
      >
        {drawer && (
          <form onSubmit={handleGuardar} className="space-y-4">
            {formError && (
              <p role="alert" className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
                {formError}
              </p>
            )}

            {(drawer.modo === 'crearPunto' || drawer.modo === 'editarPunto') && (
              <div>
                <label htmlFor="taxonomia-codigo" className="block text-sm font-medium text-slate-700">
                  Código del punto
                </label>
                <input
                  id="taxonomia-codigo"
                  required
                  maxLength={30}
                  value={codigo}
                  onChange={(e) => setCodigo(e.target.value)}
                  className={inputClass}
                  placeholder="A1-P2-N3"
                />
                <p className="mt-1 text-xs text-slate-400">Se guarda en mayúsculas y es único en la empresa.</p>
              </div>
            )}

            <div>
              <label htmlFor="taxonomia-nombre" className="block text-sm font-medium text-slate-700">
                {drawer.modo === 'crearZona' || drawer.modo === 'editarZona'
                  ? 'Nombre de la zona'
                  : 'Nombre del punto (opcional)'}
              </label>
              <input
                id="taxonomia-nombre"
                required={drawer.modo === 'crearZona' || drawer.modo === 'editarZona'}
                maxLength={200}
                value={nombre}
                onChange={(e) => setNombre(e.target.value)}
                className={inputClass}
                placeholder={
                  drawer.modo === 'crearZona' || drawer.modo === 'editarZona'
                    ? 'Picking'
                    : 'Estante A1, nivel 2'
                }
              />
            </div>

            {(drawer.modo === 'editarZona' || drawer.modo === 'editarPunto') && (
              <label htmlFor="taxonomia-activo" className="flex items-center gap-2 text-sm font-medium text-slate-700">
                <input
                  id="taxonomia-activo"
                  type="checkbox"
                  checked={activo}
                  onChange={(e) => setActivo(e.target.checked)}
                  className="h-4 w-4 rounded border-slate-300 accent-indigo-600"
                />
                Activo
              </label>
            )}

            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setDrawer(null)}
                className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
              >
                Cancelar
              </button>
              <button type="submit" disabled={guardarMutation.isPending} className={btnPrimario}>
                {guardarMutation.isPending ? 'Guardando…' : 'Guardar'}
              </button>
            </div>
          </form>
        )}
      </Drawer>
    </section>
  )
}
