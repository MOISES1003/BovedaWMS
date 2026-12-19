import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { Drawer } from '../../../components/ui/Drawer.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  crearAlmacen,
  crearUbicacion,
  crearZona,
  editarAlmacen,
  editarUbicacion,
  editarZona,
  obtenerEstructura,
  type AlmacenArbol,
  type Ubicacion,
  type ZonaArbol,
} from '../api.ts'

type DrawerState =
  | { modo: 'crearAlmacen' }
  | { modo: 'editarAlmacen'; almacen: AlmacenArbol }
  | { modo: 'crearZona'; almacen: AlmacenArbol }
  | { modo: 'editarZona'; almacen: AlmacenArbol; zona: ZonaArbol }
  | { modo: 'crearUbicacion'; almacen: AlmacenArbol; zona: ZonaArbol }
  | { modo: 'editarUbicacion'; almacen: AlmacenArbol; zona: ZonaArbol; ubicacion: Ubicacion }

const TITULOS: Record<DrawerState['modo'], string> = {
  crearAlmacen: 'Nuevo almacén',
  editarAlmacen: 'Editar almacén',
  crearZona: 'Nueva zona',
  editarZona: 'Editar zona',
  crearUbicacion: 'Nueva ubicación',
  editarUbicacion: 'Editar ubicación',
}

type Seleccion =
  | { tipo: 'almacen'; id: string }
  | { tipo: 'zona'; id: string }
  | { tipo: 'ubicacion'; id: string }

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

const inputClass =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500'
const btnPrimario =
  'rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60'
const btnSecundario =
  'rounded-md border border-slate-300 px-3 py-1.5 text-xs font-medium text-slate-700 hover:bg-slate-50'
const btnPeligro =
  'rounded-md border border-red-300 px-3 py-1.5 text-xs font-medium text-red-700 hover:bg-red-50'

/**
 * Estructura física de la empresa (spec-002): árbol a la izquierda,
 * detalle a la derecha; altas/ediciones en drawer lateral y desactivación
 * con alerta centrada tipo SweetAlert. Solo lectura para Supervisor/Operario.
 */
export function AlmacenesPage() {
  const { user } = useAuth()
  const esAdmin = user?.roles.includes('Administrador') ?? false
  const queryClient = useQueryClient()

  const [seleccion, setSeleccion] = useState<Seleccion | null>(null)
  const [drawer, setDrawer] = useState<DrawerState | null>(null)
  const [codigo, setCodigo] = useState('')
  const [nombre, setNombre] = useState('')
  const [direccion, setDireccion] = useState('')
  const [activo, setActivo] = useState(true)
  const [formError, setFormError] = useState<string | null>(null)

  const estructuraQuery = useQuery({
    queryKey: ['estructura'],
    queryFn: obtenerEstructura,
  })
  const estructura = estructuraQuery.data

  // Selección por defecto: primer almacén (pocos pasos, sin pantalla vacía).
  useEffect(() => {
    if (!seleccion && estructura && estructura.almacenes.length > 0) {
      setSeleccion({ tipo: 'almacen', id: estructura.almacenes[0].id })
    }
  }, [seleccion, estructura])

  const invalidate = () =>
    queryClient.invalidateQueries({ queryKey: ['estructura'] })

  const abrirDrawer = (estado: DrawerState) => {
    setFormError(null)
    setCodigo('')
    setNombre('')
    setDireccion('')
    setActivo(true)
    if (estado.modo === 'editarAlmacen') {
      setCodigo(estado.almacen.codigo)
      setNombre(estado.almacen.nombre)
      setDireccion(estado.almacen.direccion ?? '')
      setActivo(estado.almacen.activo)
    }
    if (estado.modo === 'editarZona') {
      setNombre(estado.zona.nombre)
      setActivo(estado.zona.activo)
    }
    if (estado.modo === 'editarUbicacion') {
      setCodigo(estado.ubicacion.codigo)
      setActivo(estado.ubicacion.activo)
    }
    setDrawer(estado)
  }

  const guardarMutation = useMutation({
    mutationFn: async () => {
      if (!drawer) throw new Error('Sin formulario abierto')
      const direccionONull = direccion.trim() || null
      switch (drawer.modo) {
        case 'crearAlmacen':
          return crearAlmacen(codigo, nombre, direccionONull)
        case 'editarAlmacen':
          return editarAlmacen(drawer.almacen.id, {
            codigo, nombre, direccion: direccionONull, activo,
          })
        case 'crearZona':
          return crearZona(drawer.almacen.id, nombre)
        case 'editarZona':
          return editarZona(drawer.zona.id, { nombre, activo })
        case 'crearUbicacion':
          return crearUbicacion(drawer.zona.id, codigo)
        case 'editarUbicacion':
          return editarUbicacion(drawer.ubicacion.id, { codigo, activo })
      }
    },
    onSuccess: async () => {
      const titulo = drawer ? TITULOS[drawer.modo] : 'Guardado'
      setDrawer(null)
      await invalidate()
      await Swal.fire({
        icon: 'success',
        title: titulo.replace('Nuevo', 'Creado').replace('Nueva', 'Creada').replace('Editar', 'Cambios guardados'),
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo guardar.')
    },
  })

  const alternarActivo = useMutation({
    mutationFn: async (accion: () => Promise<unknown>) => accion(),
    onSuccess: async () => {
      await invalidate()
      await Swal.fire({ icon: 'success', title: 'Estructura actualizada', timer: 2000, showConfirmButton: false })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo completar la acción',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const handleAlternarActivo = async (
    etiqueta: string,
    activoActual: boolean,
    accion: () => Promise<unknown>,
  ) => {
    if (activoActual) {
      const result = await Swal.fire({
        icon: 'warning',
        title: `¿Desactivar ${etiqueta}?`,
        text: 'Queda en baja lógica: no se borra y podrá reactivarse. Si tiene pedidos abiertos, el sistema lo impedirá.',
        showCancelButton: true,
        confirmButtonText: 'Sí, desactivar',
        cancelButtonText: 'Cancelar',
        confirmButtonColor: '#dc2626',
        focusCancel: true,
      })
      if (!result.isConfirmed) return
    }
    alternarActivo.mutate(accion)
  }

  const handleGuardar = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    guardarMutation.mutate()
  }

  // --- Resolución de la selección contra el árbol -------------------------
  const almacenSeleccionado =
    seleccion?.tipo === 'almacen'
      ? estructura?.almacenes.find((a) => a.id === seleccion.id)
      : undefined
  let zonaSeleccionada: { almacen: AlmacenArbol; zona: ZonaArbol } | undefined
  let ubicacionSeleccionada:
    | { almacen: AlmacenArbol; zona: ZonaArbol; ubicacion: Ubicacion }
    | undefined
  if (estructura && seleccion) {
    for (const almacen of estructura.almacenes) {
      for (const zona of almacen.zonas) {
        if (seleccion.tipo === 'zona' && zona.id === seleccion.id) {
          zonaSeleccionada = { almacen, zona }
        }
        if (seleccion.tipo === 'ubicacion') {
          const ubicacion = zona.ubicaciones.find((u) => u.id === seleccion.id)
          if (ubicacion) ubicacionSeleccionada = { almacen, zona, ubicacion }
        }
      }
    }
  }

  const claseNodo = (esActual: boolean) =>
    `flex w-full items-center justify-between gap-2 rounded-md px-2.5 py-1.5 text-left text-sm ${
      esActual ? 'bg-indigo-50 font-medium text-indigo-900 ring-1 ring-indigo-200' : 'text-slate-700 hover:bg-slate-50'
    }`

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Almacenes</h1>
          <p className="mt-1 text-sm text-slate-500">
            Estructura física{estructura ? ` de ${estructura.empresa.nombre}` : ''}.
            {esAdmin ? '' : ' Solo lectura para tu rol.'}
          </p>
        </div>
        {esAdmin && (
          <button type="button" onClick={() => abrirDrawer({ modo: 'crearAlmacen' })} className={btnPrimario}>
            Nuevo almacén
          </button>
        )}
      </div>

      {estructuraQuery.isLoading && <p className="mt-6 text-sm text-slate-500">Cargando…</p>}
      {estructuraQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {estructuraQuery.error instanceof ApiError
            ? estructuraQuery.error.message
            : 'No se pudo cargar la estructura.'}
        </p>
      )}

      {estructura && estructura.almacenes.length === 0 && (
        <div className="mt-6 rounded-lg border border-dashed border-slate-300 bg-white px-5 py-10 text-center">
          <p className="text-sm text-slate-600">
            Aún no hay almacenes. Al crear el primero se siembra la zona «General» con su ubicación «GENERAL».
          </p>
          {esAdmin && (
            <button
              type="button"
              onClick={() => abrirDrawer({ modo: 'crearAlmacen' })}
              className={`${btnPrimario} mt-4`}
            >
              Crear el primer almacén
            </button>
          )}
        </div>
      )}

      {estructura && estructura.almacenes.length > 0 && (
        <div className="mt-5 grid gap-4 lg:grid-cols-[22rem_1fr]">
          {/* Árbol */}
          <div className="rounded-lg border border-slate-200 bg-white p-3">
            <p className="px-2 pb-2 text-xs font-semibold tracking-wide text-slate-400 uppercase">
              {estructura.empresa.nombre}
            </p>
            <ul className="space-y-1">
              {estructura.almacenes.map((almacen) => (
                <li key={almacen.id}>
                  <button
                    type="button"
                    onClick={() => setSeleccion({ tipo: 'almacen', id: almacen.id })}
                    className={claseNodo(seleccion?.tipo === 'almacen' && seleccion.id === almacen.id)}
                  >
                    <span>
                      <span className="font-mono text-xs text-slate-400">{almacen.codigo}</span>{' '}
                      {almacen.nombre}
                    </span>
                    <BadgeActivo activo={almacen.activo} />
                  </button>
                  <ul className="mt-1 ml-4 space-y-1 border-l border-slate-200 pl-3">
                    {almacen.zonas.map((zona) => (
                      <li key={zona.id}>
                        <button
                          type="button"
                          onClick={() => setSeleccion({ tipo: 'zona', id: zona.id })}
                          className={claseNodo(seleccion?.tipo === 'zona' && seleccion.id === zona.id)}
                        >
                          <span>{zona.nombre}</span>
                          <BadgeActivo activo={zona.activo} />
                        </button>
                        <ul className="mt-1 ml-4 space-y-1 border-l border-slate-200 pl-3">
                          {zona.ubicaciones.map((ubicacion) => (
                            <li key={ubicacion.id}>
                              <button
                                type="button"
                                onClick={() => setSeleccion({ tipo: 'ubicacion', id: ubicacion.id })}
                                className={claseNodo(seleccion?.tipo === 'ubicacion' && seleccion.id === ubicacion.id)}
                              >
                                <span className="font-mono text-xs">{ubicacion.codigo}</span>
                                <BadgeActivo activo={ubicacion.activo} />
                              </button>
                            </li>
                          ))}
                          {zona.ubicaciones.length === 0 && (
                            <li className="px-2 py-1 text-xs text-slate-400">Sin ubicaciones</li>
                          )}
                        </ul>
                      </li>
                    ))}
                    {almacen.zonas.length === 0 && (
                      <li className="px-2 py-1 text-xs text-slate-400">Sin zonas</li>
                    )}
                  </ul>
                </li>
              ))}
            </ul>
          </div>

          {/* Detalle */}
          <div className="h-fit rounded-lg border border-slate-200 bg-white p-5">
            {almacenSeleccionado && (
              <>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="text-lg font-semibold text-slate-900">
                      <span className="font-mono text-sm text-slate-400">{almacenSeleccionado.codigo}</span>{' '}
                      {almacenSeleccionado.nombre}
                    </h2>
                    <p className="mt-1 text-sm text-slate-500">
                      {almacenSeleccionado.direccion ?? 'Sin dirección registrada'}
                    </p>
                  </div>
                  <BadgeActivo activo={almacenSeleccionado.activo} />
                </div>
                <p className="mt-3 text-sm text-slate-600">
                  {almacenSeleccionado.zonas.length} zona(s) ·{' '}
                  {almacenSeleccionado.zonas.reduce((n, z) => n + z.ubicaciones.length, 0)} ubicación(es)
                </p>
                {esAdmin && (
                  <div className="mt-4 flex flex-wrap gap-2">
                    <button type="button" onClick={() => abrirDrawer({ modo: 'editarAlmacen', almacen: almacenSeleccionado })} className={btnSecundario}>
                      Editar
                    </button>
                    <button type="button" onClick={() => abrirDrawer({ modo: 'crearZona', almacen: almacenSeleccionado })} className={btnSecundario}>
                      Nueva zona
                    </button>
                    <button
                      type="button"
                      className={almacenSeleccionado.activo ? btnPeligro : btnSecundario}
                      onClick={() =>
                        void handleAlternarActivo(
                          'este almacén',
                          almacenSeleccionado.activo,
                          () =>
                            editarAlmacen(almacenSeleccionado.id, {
                              codigo: almacenSeleccionado.codigo,
                              nombre: almacenSeleccionado.nombre,
                              direccion: almacenSeleccionado.direccion,
                              activo: !almacenSeleccionado.activo,
                            }),
                        )
                      }
                    >
                      {almacenSeleccionado.activo ? 'Desactivar' : 'Reactivar'}
                    </button>
                  </div>
                )}
              </>
            )}

            {zonaSeleccionada && (
              <>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="text-lg font-semibold text-slate-900">{zonaSeleccionada.zona.nombre}</h2>
                    <p className="mt-1 text-sm text-slate-500">
                      Zona de{' '}
                      <span className="font-mono text-xs">{zonaSeleccionada.almacen.codigo}</span>{' '}
                      {zonaSeleccionada.almacen.nombre}
                    </p>
                  </div>
                  <BadgeActivo activo={zonaSeleccionada.zona.activo} />
                </div>
                <p className="mt-3 text-sm text-slate-600">
                  {zonaSeleccionada.zona.ubicaciones.length} ubicación(es)
                </p>
                {esAdmin && (
                  <div className="mt-4 flex flex-wrap gap-2">
                    <button
                      type="button"
                      onClick={() => abrirDrawer({ modo: 'editarZona', almacen: zonaSeleccionada.almacen, zona: zonaSeleccionada.zona })}
                      className={btnSecundario}
                    >
                      Editar
                    </button>
                    <button
                      type="button"
                      onClick={() => abrirDrawer({ modo: 'crearUbicacion', almacen: zonaSeleccionada.almacen, zona: zonaSeleccionada.zona })}
                      className={btnSecundario}
                    >
                      Nueva ubicación
                    </button>
                    <button
                      type="button"
                      className={zonaSeleccionada.zona.activo ? btnPeligro : btnSecundario}
                      onClick={() =>
                        void handleAlternarActivo(
                          'esta zona',
                          zonaSeleccionada.zona.activo,
                          () =>
                            editarZona(zonaSeleccionada.zona.id, {
                              nombre: zonaSeleccionada.zona.nombre,
                              activo: !zonaSeleccionada.zona.activo,
                            }),
                        )
                      }
                    >
                      {zonaSeleccionada.zona.activo ? 'Desactivar' : 'Reactivar'}
                    </button>
                  </div>
                )}
              </>
            )}

            {ubicacionSeleccionada && (
              <>
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div>
                    <h2 className="text-lg font-semibold text-slate-900">
                      <span className="font-mono">{ubicacionSeleccionada.ubicacion.codigo}</span>
                    </h2>
                    <p className="mt-1 text-sm text-slate-500">
                      {ubicacionSeleccionada.zona.nombre} ·{' '}
                      <span className="font-mono text-xs">{ubicacionSeleccionada.almacen.codigo}</span>{' '}
                      {ubicacionSeleccionada.almacen.nombre}
                    </p>
                  </div>
                  <BadgeActivo activo={ubicacionSeleccionada.ubicacion.activo} />
                </div>
                {esAdmin && (
                  <div className="mt-4 flex flex-wrap gap-2">
                    <button
                      type="button"
                      onClick={() =>
                        abrirDrawer({
                          modo: 'editarUbicacion',
                          almacen: ubicacionSeleccionada.almacen,
                          zona: ubicacionSeleccionada.zona,
                          ubicacion: ubicacionSeleccionada.ubicacion,
                        })
                      }
                      className={btnSecundario}
                    >
                      Editar
                    </button>
                    <button
                      type="button"
                      className={ubicacionSeleccionada.ubicacion.activo ? btnPeligro : btnSecundario}
                      onClick={() =>
                        void handleAlternarActivo(
                          'esta ubicación',
                          ubicacionSeleccionada.ubicacion.activo,
                          () =>
                            editarUbicacion(ubicacionSeleccionada.ubicacion.id, {
                              codigo: ubicacionSeleccionada.ubicacion.codigo,
                              activo: !ubicacionSeleccionada.ubicacion.activo,
                            }),
                        )
                      }
                    >
                      {ubicacionSeleccionada.ubicacion.activo ? 'Desactivar' : 'Reactivar'}
                    </button>
                  </div>
                )}
              </>
            )}

            {!almacenSeleccionado && !zonaSeleccionada && !ubicacionSeleccionada && (
              <p className="text-sm text-slate-500">Selecciona un almacén, zona o ubicación del árbol.</p>
            )}
          </div>
        </div>
      )}

      <Drawer
        open={drawer !== null}
        title={drawer ? TITULOS[drawer.modo] : ''}
        onClose={() => setDrawer(null)}
      >
        {drawer && (
          <form onSubmit={handleGuardar} className="space-y-4">
            {formError && (
              <p role="alert" className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
                {formError}
              </p>
            )}

            {(drawer.modo === 'crearZona' || drawer.modo === 'editarZona' ||
              drawer.modo === 'crearUbicacion' || drawer.modo === 'editarUbicacion') && (
              <p className="text-sm text-slate-500">
                {drawer.almacen.codigo} · {drawer.almacen.nombre}
                {drawer.modo !== 'crearZona' && ` · ${drawer.zona.nombre}`}
              </p>
            )}

            {(drawer.modo === 'crearAlmacen' || drawer.modo === 'editarAlmacen' ||
              drawer.modo === 'crearUbicacion' || drawer.modo === 'editarUbicacion') && (
              <div>
                <label htmlFor="codigo" className="block text-sm font-medium text-slate-700">
                  {drawer.modo === 'crearUbicacion' || drawer.modo === 'editarUbicacion'
                    ? 'Código de la ubicación'
                    : 'Código del almacén'}
                </label>
                <input
                  id="codigo" required value={codigo} onChange={(e) => setCodigo(e.target.value)}
                  className={inputClass}
                  placeholder={drawer.modo.startsWith('crearUbicacion') || drawer.modo.startsWith('editarUbicacion') ? 'A1-P2-N3' : 'ALM-01'}
                />
                <p className="mt-1 text-xs text-slate-400">Se guarda en mayúsculas.</p>
              </div>
            )}

            {(drawer.modo === 'crearAlmacen' || drawer.modo === 'editarAlmacen' ||
              drawer.modo === 'crearZona' || drawer.modo === 'editarZona') && (
              <div>
                <label htmlFor="nombre" className="block text-sm font-medium text-slate-700">
                  {drawer.modo === 'crearZona' || drawer.modo === 'editarZona' ? 'Nombre de la zona' : 'Nombre'}
                </label>
                <input
                  id="nombre" required value={nombre} onChange={(e) => setNombre(e.target.value)}
                  className={inputClass}
                  placeholder={drawer.modo === 'crearZona' ? 'Picking' : undefined}
                />
              </div>
            )}

            {(drawer.modo === 'crearAlmacen' || drawer.modo === 'editarAlmacen') && (
              <div>
                <label htmlFor="direccion" className="block text-sm font-medium text-slate-700">
                  Dirección <span className="font-normal text-slate-400">(opcional)</span>
                </label>
                <input
                  id="direccion" value={direccion} onChange={(e) => setDireccion(e.target.value)}
                  className={inputClass}
                />
              </div>
            )}

            {(drawer.modo === 'editarAlmacen' || drawer.modo === 'editarZona' ||
              drawer.modo === 'editarUbicacion') && (
              <label htmlFor="activo" className="flex items-center gap-2 text-sm font-medium text-slate-700">
                <input
                  id="activo" type="checkbox" checked={activo}
                  onChange={(e) => setActivo(e.target.checked)}
                  className="h-4 w-4 rounded border-slate-300 accent-indigo-600"
                />
                Activo
              </label>
            )}

            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button" onClick={() => setDrawer(null)}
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
