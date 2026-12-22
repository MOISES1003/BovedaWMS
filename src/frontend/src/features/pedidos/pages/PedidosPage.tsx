import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router-dom'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { StatusBadge } from '../../../components/ui/StatusBadge.tsx'
import { ApiError } from '../../../lib/api.ts'
import { obtenerEstructura } from '../../almacen/api.ts'
import { ESTADOS_PEDIDO } from '../estados.ts'
import { listarClientes, listarPedidos } from '../api.ts'

/**
 * Listado filtrable de pedidos (spec-004): estado, almacén, cliente y
 * búsqueda por número/cliente/dirección. El Operario consulta; solo
 * Supervisor/Administrador crean y editan.
 */
export function PedidosPage() {
  const { user } = useAuth()
  const puedeEditar =
    user?.roles.some((r) => r === 'Administrador' || r === 'Supervisor') ?? false

  const [searchParams] = useSearchParams()
  const [estado, setEstado] = useState('')
  const [almacenId, setAlmacenId] = useState('')
  const [clienteId, setClienteId] = useState(searchParams.get('clienteId') ?? '')
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const pageSize = 20

  const estructuraQuery = useQuery({
    queryKey: ['estructura'],
    queryFn: obtenerEstructura,
  })
  const clientesQuery = useQuery({
    queryKey: ['clientes', 'selector'],
    queryFn: () => listarClientes('', 1, 100),
  })
  const pedidosQuery = useQuery({
    queryKey: ['pedidos', estado, almacenId, clienteId, search, page],
    queryFn: () =>
      listarPedidos({
        estado: estado || undefined,
        almacenId: almacenId || undefined,
        clienteId: clienteId || undefined,
        search,
        page,
        pageSize,
      }),
  })

  const datos = pedidosQuery.data
  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / datos.pageSize)) : 1
  const almacenes = estructuraQuery.data?.almacenes ?? []
  const clientes = clientesQuery.data?.items ?? []

  const opcionesEstado = [
    { value: '', label: 'Todos los estados' },
    ...ESTADOS_PEDIDO.map((e) => ({ value: e, label: e })),
  ]
  const opcionesAlmacen = [
    { value: '', label: 'Todos los almacenes' },
    ...almacenes.map((a) => ({ value: a.id, label: `${a.codigo} · ${a.nombre}` })),
  ]
  const opcionesCliente = [
    { value: '', label: 'Todos los clientes' },
    ...clientes.map((c) => ({ value: c.id, label: c.nombre, description: c.tipo })),
  ]

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Pedidos</h1>
          <p className="mt-1 text-sm text-slate-500">
            Pedidos manuales de la empresa con su estado y trazabilidad.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <Link
            to="/clientes"
            className="rounded-md border border-slate-300 px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Clientes
          </Link>
          {puedeEditar && (
            <Link
              to="/pedidos/nuevo"
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
            >
              Nuevo pedido
            </Link>
          )}
        </div>
      </div>

      <div className="mt-5 grid gap-3 rounded-lg border border-slate-200 bg-white p-4 md:grid-cols-2 lg:grid-cols-4">
        <div>
          <SelectAutocomplete
            label="Estado"
            placeholder="Todos los estados"
            options={opcionesEstado}
            value={estado}
            onChange={(valor) => {
              setEstado(valor)
              setPage(1)
            }}
          />
        </div>
        <div>
          <SelectAutocomplete
            label="Almacén de origen"
            placeholder="Todos los almacenes"
            options={opcionesAlmacen}
            value={almacenId}
            onChange={(valor) => {
              setAlmacenId(valor)
              setPage(1)
            }}
            loading={estructuraQuery.isLoading}
            emptyText="No hay almacenes"
          />
        </div>
        <div>
          <SelectAutocomplete
            label="Cliente"
            placeholder="Todos los clientes"
            options={opcionesCliente}
            value={clienteId}
            onChange={(valor) => {
              setClienteId(valor)
              setPage(1)
            }}
            loading={clientesQuery.isLoading}
            emptyText="No hay clientes"
          />
        </div>
        <div>
          <label htmlFor="filtro-buscar" className="block text-xs font-medium text-slate-600">
            Buscar
          </label>
          <input
            id="filtro-buscar"
            type="search"
            value={search}
            onChange={(e) => {
              setSearch(e.target.value)
              setPage(1)
            }}
            placeholder="Número, cliente o dirección…"
            className="mt-1 w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
          />
        </div>
      </div>

      {pedidosQuery.isLoading && (
        <p className="mt-6 text-sm text-slate-500">Cargando pedidos…</p>
      )}
      {pedidosQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {pedidosQuery.error instanceof ApiError
            ? pedidosQuery.error.message
            : 'No se pudieron cargar los pedidos.'}
        </p>
      )}

      {datos && (
        <>
          <p className="mt-4 text-sm text-slate-500">
            {datos.total} pedido{datos.total === 1 ? '' : 's'}
          </p>
          <div className="mt-2 overflow-x-auto rounded-lg border border-slate-200 bg-white">
            <table className="min-w-full text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
                <tr>
                  <th className="px-4 py-3 font-medium">Número</th>
                  <th className="px-4 py-3 font-medium">Estado</th>
                  <th className="px-4 py-3 font-medium">Cliente</th>
                  <th className="px-4 py-3 font-medium">Almacén origen</th>
                  <th className="px-4 py-3 font-medium">Entrega</th>
                  <th className="px-4 py-3 font-medium">Líneas</th>
                  <th className="px-4 py-3 font-medium">Creado</th>
                  <th className="px-4 py-3 font-medium">Acciones</th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((pedido) => (
                  <tr key={pedido.id} className="border-b border-slate-100 last:border-0">
                    <td className="px-4 py-3 font-mono text-xs font-medium text-slate-900">
                      <Link to={`/pedidos/${pedido.id}`} className="hover:underline">
                        {pedido.numero}
                      </Link>
                    </td>
                    <td className="px-4 py-3">
                      <StatusBadge estado={pedido.estado} />
                    </td>
                    <td className="px-4 py-3 text-slate-800">{pedido.clienteNombre}</td>
                    <td className="px-4 py-3 text-slate-600">
                      {pedido.almacenCodigo} · {pedido.almacenNombre}
                    </td>
                    <td className="max-w-xs truncate px-4 py-3 text-slate-600">
                      {pedido.direccionEntrega}
                    </td>
                    <td className="px-4 py-3 text-slate-600">{pedido.cantidadLineas}</td>
                    <td className="px-4 py-3 text-xs text-slate-500">
                      {new Date(pedido.creadoEn).toLocaleString('es-PE')}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-2">
                        <Link
                          to={`/pedidos/${pedido.id}`}
                          className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                        >
                          Ver
                        </Link>
                        {puedeEditar && pedido.estado === 'Registrado' && (
                          <Link
                            to={`/pedidos/${pedido.id}/editar`}
                            className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                          >
                            Editar
                          </Link>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
                {datos.items.length === 0 && (
                  <tr>
                    <td colSpan={8} className="px-4 py-6 text-center text-slate-500">
                      Sin pedidos para este criterio.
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
    </section>
  )
}
