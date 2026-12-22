import { useMemo, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'
import { Link } from 'react-router-dom'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { Drawer } from '../../../components/ui/Drawer.tsx'
import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { ApiError } from '../../../lib/api.ts'
import {
  crearProducto,
  editarProducto,
  listarProductos,
  listarUnidadesEmpresa,
  type Producto,
  type UnidadMedidaEmpresa,
} from '../api.ts'
import { LotesDrawer } from '../components/LotesDrawer.tsx'

type FiltroEstado = 'todos' | 'activos' | 'inactivos'

const OPCIONES_ESTADO: { value: FiltroEstado; label: string }[] = [
  { value: 'todos', label: 'Todos los estados' },
  { value: 'activos', label: 'Solo activos' },
  { value: 'inactivos', label: 'Solo inactivos' },
]

type DrawerProducto =
  | { modo: 'crear' }
  | { modo: 'editar'; producto: Producto }
  | null

const CLASE_INPUT =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500'

function descripcionUnidad(unidad: UnidadMedidaEmpresa): string {
  const decimales = unidad.admiteDecimales
    ? `${unidad.decimales} decimal${unidad.decimales === 1 ? '' : 'es'}`
    : 'Sin decimales'
  return `${decimales} · mín. ${unidad.cantidadMinima} · inc. ${unidad.incremento} · guía: ${unidad.descripcion}`
}

/**
 * Productos y lotes (spec-003, enmienda 2026-12-22): tabla filtrable del
 * catálogo, alta/edición en drawer lateral y lotes del producto en otro
 * drawer. La unidad de medida se elige entre las configuradas y activas de
 * la empresa con SelectAutocomplete (ADR-0008/0009). Solo el Administrador
 * edita; el resto de roles internos solo consulta.
 */
export function ProductosPage() {
  const { user } = useAuth()
  const esAdmin = user?.roles.includes('Administrador') ?? false
  const queryClient = useQueryClient()

  const [search, setSearch] = useState('')
  const [filtroEstado, setFiltroEstado] = useState<FiltroEstado>('todos')
  const [page, setPage] = useState(1)
  const pageSize = 20

  const [drawerProducto, setDrawerProducto] = useState<DrawerProducto>(null)
  const [productoLotes, setProductoLotes] = useState<Producto | null>(null)

  const [sku, setSku] = useState('')
  const [nombre, setNombre] = useState('')
  const [descripcion, setDescripcion] = useState('')
  const [unidadMedidaId, setUnidadMedidaId] = useState('')
  const [errorUnidad, setErrorUnidad] = useState<string | null>(null)
  const [codigoBarras, setCodigoBarras] = useState('')
  const [requiereLote, setRequiereLote] = useState(false)
  const [activo, setActivo] = useState(true)
  const [formError, setFormError] = useState<string | null>(null)

  const activoFiltro =
    filtroEstado === 'activos' ? true : filtroEstado === 'inactivos' ? false : undefined

  const productosQuery = useQuery({
    queryKey: ['productos', search, filtroEstado, page],
    queryFn: () => listarProductos(search, page, pageSize, activoFiltro),
  })
  const unidadesQuery = useQuery({
    queryKey: ['unidades-empresa'],
    queryFn: listarUnidadesEmpresa,
  })

  const opcionesUnidad = useMemo(() => {
    const configuradas = unidadesQuery.data ?? []
    const productoActual =
      drawerProducto?.modo === 'editar' ? drawerProducto.producto : null
    const opciones = configuradas
      .filter((u) => u.activo || u.unidadMedidaId === productoActual?.unidadMedidaId)
      .map((u) => ({
        value: u.unidadMedidaId,
        label: `${u.codigo} · ${u.nombre}${u.activo ? '' : ' (inactiva)'}`,
        description: descripcionUnidad(u),
      }))
    return opciones
  }, [unidadesQuery.data, drawerProducto])

  const invalidar = async () => {
    await queryClient.invalidateQueries({ queryKey: ['productos'] })
    await queryClient.invalidateQueries({ queryKey: ['catalogo-buscar'] })
  }

  const limpiarFormulario = () => {
    setSku('')
    setNombre('')
    setDescripcion('')
    setUnidadMedidaId('')
    setErrorUnidad(null)
    setCodigoBarras('')
    setRequiereLote(false)
    setActivo(true)
    setFormError(null)
  }

  const abrirCrear = () => {
    limpiarFormulario()
    setDrawerProducto({ modo: 'crear' })
  }

  const abrirEditar = (producto: Producto) => {
    setSku(producto.sku)
    setNombre(producto.nombre)
    setDescripcion(producto.descripcion ?? '')
    setUnidadMedidaId(producto.unidadMedidaId)
    setErrorUnidad(null)
    setCodigoBarras(producto.codigoBarras ?? '')
    setRequiereLote(producto.requiereLote)
    setActivo(producto.activo)
    setFormError(null)
    setDrawerProducto({ modo: 'editar', producto })
  }

  const guardarMutation = useMutation({
    mutationFn: () => {
      const datos = {
        sku,
        nombre,
        descripcion: descripcion.trim() || null,
        unidadMedidaId,
        codigoBarras: codigoBarras.trim() || null,
        requiereLote,
      }
      if (drawerProducto?.modo === 'crear') return crearProducto(datos)
      if (drawerProducto?.modo === 'editar') {
        return editarProducto(drawerProducto.producto.id, { ...datos, activo })
      }
      throw new Error('Sin producto en edición.')
    },
    onSuccess: async () => {
      const eraEdicion = drawerProducto?.modo === 'editar'
      setDrawerProducto(null)
      limpiarFormulario()
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: eraEdicion ? 'Producto actualizado' : 'Producto creado',
        timer: 1800,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(
        err instanceof ApiError ? err.message : 'No se pudo guardar el producto.',
      )
    },
  })

  const activoMutation = useMutation({
    mutationFn: (producto: Producto) =>
      editarProducto(producto.id, {
        sku: producto.sku,
        nombre: producto.nombre,
        descripcion: producto.descripcion,
        unidadMedidaId: producto.unidadMedidaId,
        codigoBarras: producto.codigoBarras,
        requiereLote: producto.requiereLote,
        activo: !producto.activo,
      }),
    onSuccess: async (_dato, producto) => {
      await invalidar()
      await Swal.fire({
        icon: 'success',
        title: producto.activo ? 'Producto desactivado' : 'Producto reactivado',
        timer: 1800,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo actualizar el producto',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const handleGuardar = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    if (!unidadMedidaId) {
      setErrorUnidad('Selecciona una unidad de medida.')
      return
    }
    guardarMutation.mutate()
  }

  const handleCambiarActivo = async (producto: Producto) => {
    if (!producto.activo) {
      activoMutation.mutate(producto)
      return
    }
    const result = await Swal.fire({
      icon: 'warning',
      title: '¿Desactivar este producto?',
      text: `«${producto.nombre}» (${producto.sku}) dejará de aparecer en las búsquedas de formularios de Pedidos e Inventario, pero seguirá visible en este listado.`,
      showCancelButton: true,
      confirmButtonText: 'Sí, desactivar',
      cancelButtonText: 'Cancelar',
      confirmButtonColor: '#dc2626',
      focusCancel: true,
    })
    if (result.isConfirmed) activoMutation.mutate(producto)
  }

  const datos = productosQuery.data
  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / datos.pageSize)) : 1

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">
            Productos y lotes
          </h1>
          <p className="mt-1 text-sm text-slate-500">
            Catálogo de artículos de tu empresa con SKU único, unidad de medida y lotes opcionales.
          </p>
        </div>
        {esAdmin && (
          <button
            type="button"
            onClick={abrirCrear}
            className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
          >
            Nuevo producto
          </button>
        )}
      </div>

      <div className="mt-5 flex flex-wrap items-center gap-3">
        <input
          type="search"
          value={search}
          onChange={(e) => {
            setSearch(e.target.value)
            setPage(1)
          }}
          placeholder="Buscar por nombre, SKU o código de barras…"
          aria-label="Buscar productos"
          className="w-full max-w-md rounded-md border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
        />
        <SelectAutocomplete
          label="Estado"
          hideLabel
          className="w-52"
          options={OPCIONES_ESTADO}
          value={filtroEstado}
          onChange={(valor) => {
            setFiltroEstado(valor as FiltroEstado)
            setPage(1)
          }}
        />
        {datos && (
          <span className="text-sm text-slate-500">
            {datos.total} producto{datos.total === 1 ? '' : 's'}
          </span>
        )}
      </div>

      {productosQuery.isLoading && (
        <p className="mt-6 text-sm text-slate-500">Cargando productos…</p>
      )}
      {productosQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {productosQuery.error instanceof ApiError
            ? productosQuery.error.message
            : 'No se pudieron cargar los productos.'}
        </p>
      )}

      {datos && (
        <>
          <div className="mt-4 overflow-x-auto rounded-lg border border-slate-200 bg-white">
            <table className="min-w-full text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
                <tr>
                  <th className="px-4 py-3 font-medium">SKU</th>
                  <th className="px-4 py-3 font-medium">Nombre</th>
                  <th className="px-4 py-3 font-medium">Unidad</th>
                  <th className="px-4 py-3 font-medium">Código de barras</th>
                  <th className="px-4 py-3 font-medium">Lotes</th>
                  <th className="px-4 py-3 font-medium">Estado</th>
                  <th className="px-4 py-3 font-medium">Acciones</th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((producto) => (
                  <tr
                    key={producto.id}
                    className="border-b border-slate-100 last:border-0"
                  >
                    <td className="px-4 py-3 font-mono text-xs font-medium text-slate-900">
                      {producto.sku}
                    </td>
                    <td className="px-4 py-3">
                      <span className="block font-medium text-slate-900">
                        {producto.nombre}
                      </span>
                      {producto.descripcion && (
                        <span className="block max-w-xs truncate text-xs text-slate-500">
                          {producto.descripcion}
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-slate-600">
                      <span className="block font-medium text-slate-800">
                        {producto.unidadMedida} · {producto.unidadMedidaNombre}
                      </span>
                      <span className="block text-xs text-slate-500">
                        {producto.decimales === 0
                          ? 'Sin decimales'
                          : `${producto.decimales} decimal${producto.decimales === 1 ? '' : 'es'}`}{' '}
                        · mín. {producto.cantidadMinima} · inc. {producto.incremento}
                      </span>
                    </td>
                    <td className="px-4 py-3 font-mono text-xs text-slate-600">
                      {producto.codigoBarras ?? '—'}
                    </td>
                    <td className="px-4 py-3">
                      {producto.requiereLote ? (
                        <span className="rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-medium text-amber-800">
                          Requiere lote
                        </span>
                      ) : (
                        <span className="text-xs text-slate-500">Opcional</span>
                      )}
                    </td>
                    <td className="px-4 py-3">
                      {producto.activo ? (
                        <span className="rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-700">
                          Activo
                        </span>
                      ) : (
                        <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-600">
                          Inactivo
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-2">
                        <button
                          type="button"
                          onClick={() => setProductoLotes(producto)}
                          className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                        >
                          Lotes
                        </button>
                        {esAdmin && (
                          <>
                            <button
                              type="button"
                              onClick={() => abrirEditar(producto)}
                              className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                            >
                              Editar
                            </button>
                            <button
                              type="button"
                              onClick={() => void handleCambiarActivo(producto)}
                              className={
                                producto.activo
                                  ? 'rounded-md border border-red-300 px-2.5 py-1 text-xs font-medium text-red-700 hover:bg-red-50'
                                  : 'rounded-md border border-indigo-300 px-2.5 py-1 text-xs font-medium text-indigo-700 hover:bg-indigo-50'
                              }
                            >
                              {producto.activo ? 'Desactivar' : 'Reactivar'}
                            </button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
                {datos.items.length === 0 && (
                  <tr>
                    <td
                      colSpan={7}
                      className="px-4 py-6 text-center text-slate-500"
                    >
                      Sin productos para este criterio.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          {totalPaginas > 1 && (
            <div className="mt-3 flex items-center justify-between text-sm text-slate-600">
              <span>
                Página {datos.page} de {totalPaginas}
              </span>
              <div className="flex gap-2">
                <button
                  type="button"
                  disabled={page <= 1}
                  onClick={() => setPage((p) => Math.max(1, p - 1))}
                  className="rounded-md border border-slate-300 px-3 py-1.5 font-medium hover:bg-slate-50 disabled:opacity-40"
                >
                  Anterior
                </button>
                <button
                  type="button"
                  disabled={page >= totalPaginas}
                  onClick={() => setPage((p) => p + 1)}
                  className="rounded-md border border-slate-300 px-3 py-1.5 font-medium hover:bg-slate-50 disabled:opacity-40"
                >
                  Siguiente
                </button>
              </div>
            </div>
          )}
        </>
      )}

      <Drawer
        open={drawerProducto !== null}
        title={drawerProducto?.modo === 'editar' ? 'Editar producto' : 'Nuevo producto'}
        onClose={() => setDrawerProducto(null)}
      >
        <form onSubmit={handleGuardar} className="space-y-4">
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
              htmlFor="producto-sku"
              className="block text-sm font-medium text-slate-700"
            >
              SKU
            </label>
            <input
              id="producto-sku"
              required
              maxLength={50}
              value={sku}
              onChange={(e) => setSku(e.target.value)}
              className={CLASE_INPUT}
              placeholder="Ej. SKU-001"
            />
            <p className="mt-1 text-xs text-slate-400">
              Único por empresa; se guarda en mayúsculas.
            </p>
          </div>
          <div>
            <label
              htmlFor="producto-nombre"
              className="block text-sm font-medium text-slate-700"
            >
              Nombre
            </label>
            <input
              id="producto-nombre"
              required
              maxLength={200}
              value={nombre}
              onChange={(e) => setNombre(e.target.value)}
              className={CLASE_INPUT}
              placeholder="Ej. Arroz extra"
            />
          </div>
          <div>
            <label
              htmlFor="producto-descripcion"
              className="block text-sm font-medium text-slate-700"
            >
              Descripción
            </label>
            <textarea
              id="producto-descripcion"
              rows={2}
              maxLength={500}
              value={descripcion}
              onChange={(e) => setDescripcion(e.target.value)}
              className={CLASE_INPUT}
              placeholder="Opcional"
            />
          </div>
          <div className="grid grid-cols-2 gap-3">
            <div>
              <SelectAutocomplete
                label="Unidad de medida"
                placeholder="Buscar unidad…"
                options={opcionesUnidad}
                value={unidadMedidaId}
                onChange={(valor) => {
                  setUnidadMedidaId(valor)
                  setErrorUnidad(null)
                }}
                loading={unidadesQuery.isLoading}
                emptyText="No hay unidades activas configuradas"
                error={errorUnidad ?? undefined}
                helpText="Solo unidades configuradas y activas de tu empresa."
              />
              {!unidadesQuery.isLoading && opcionesUnidad.length === 0 && (
                <p className="mt-1 text-xs text-amber-700">
                  Configura unidades en{' '}
                  <Link to="/unidades" className="underline">
                    Unidades de medida
                  </Link>
                  .
                </p>
              )}
            </div>
            <div>
              <label
                htmlFor="producto-codigo-barras"
                className="block text-sm font-medium text-slate-700"
              >
                Código de barras
              </label>
              <input
                id="producto-codigo-barras"
                maxLength={50}
                value={codigoBarras}
                onChange={(e) => setCodigoBarras(e.target.value)}
                className={CLASE_INPUT}
                placeholder="Opcional (dato)"
              />
            </div>
          </div>
          <label className="flex items-start gap-2 text-sm text-slate-700">
            <input
              type="checkbox"
              checked={requiereLote}
              onChange={(e) => setRequiereLote(e.target.checked)}
              className="mt-0.5 h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
            />
            <span>
              Requiere lote
              <span className="block text-xs text-slate-400">
                Los productos que lo requieren se controlan por lote en
                inventario; los lotes se gestionan desde «Lotes».
              </span>
            </span>
          </label>
          {drawerProducto?.modo === 'editar' && (
            <label className="flex items-center gap-2 text-sm text-slate-700">
              <input
                type="checkbox"
                checked={activo}
                onChange={(e) => setActivo(e.target.checked)}
                className="h-4 w-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500"
              />
              Producto activo
            </label>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={() => setDrawerProducto(null)}
              className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit"
              disabled={guardarMutation.isPending}
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
            >
              {guardarMutation.isPending
                ? 'Guardando…'
                : drawerProducto?.modo === 'editar'
                  ? 'Guardar cambios'
                  : 'Crear producto'}
            </button>
          </div>
        </form>
      </Drawer>

      {productoLotes && (
        <LotesDrawer
          producto={productoLotes}
          esAdmin={esAdmin}
          onClose={() => setProductoLotes(null)}
        />
      )}
    </section>
  )
}
