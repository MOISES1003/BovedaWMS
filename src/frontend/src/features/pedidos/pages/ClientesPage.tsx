import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { ApiError } from '../../../lib/api.ts'
import { listarClientes, type Cliente } from '../api.ts'
import { ClienteDrawer } from '../components/ClienteDrawer.tsx'

/**
 * Clientes como dato maestro mínimo (spec-004): listado, alta rápida y
 * edición. Sin cuenta de usuario (eso es spec-008).
 */
export function ClientesPage() {
  const { user } = useAuth()
  const puedeEditar =
    user?.roles.some((r) => r === 'Administrador' || r === 'Supervisor') ?? false

  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const pageSize = 20
  const [drawerAbierto, setDrawerAbierto] = useState(false)
  const [clienteEnEdicion, setClienteEnEdicion] = useState<Cliente | null>(null)

  const clientesQuery = useQuery({
    queryKey: ['clientes', 'listado', search, page],
    queryFn: () => listarClientes(search, page, pageSize),
  })

  const datos = clientesQuery.data
  const totalPaginas = datos ? Math.max(1, Math.ceil(datos.total / datos.pageSize)) : 1

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Clientes</h1>
          <p className="mt-1 text-sm text-slate-500">
            Datos mínimos de los clientes para registrar pedidos.
          </p>
        </div>
        {puedeEditar && (
          <button
            type="button"
            onClick={() => {
              setClienteEnEdicion(null)
              setDrawerAbierto(true)
            }}
            className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
          >
            Nuevo cliente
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
          placeholder="Buscar por nombre, email o teléfono…"
          aria-label="Buscar clientes"
          className="w-full max-w-md rounded-md border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
        />
        {datos && (
          <span className="text-sm text-slate-500">
            {datos.total} cliente{datos.total === 1 ? '' : 's'}
          </span>
        )}
      </div>

      {clientesQuery.isLoading && (
        <p className="mt-6 text-sm text-slate-500">Cargando clientes…</p>
      )}
      {clientesQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {clientesQuery.error instanceof ApiError
            ? clientesQuery.error.message
            : 'No se pudieron cargar los clientes.'}
        </p>
      )}

      {datos && (
        <>
          <div className="mt-4 overflow-x-auto rounded-lg border border-slate-200 bg-white">
            <table className="min-w-full text-sm">
              <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
                <tr>
                  <th className="px-4 py-3 font-medium">Nombre</th>
                  <th className="px-4 py-3 font-medium">Tipo</th>
                  <th className="px-4 py-3 font-medium">Email</th>
                  <th className="px-4 py-3 font-medium">Teléfono</th>
                  <th className="px-4 py-3 font-medium">Dirección</th>
                  <th className="px-4 py-3 font-medium">Acciones</th>
                </tr>
              </thead>
              <tbody>
                {datos.items.map((cliente) => (
                  <tr key={cliente.id} className="border-b border-slate-100 last:border-0">
                    <td className="px-4 py-3 font-medium text-slate-900">{cliente.nombre}</td>
                    <td className="px-4 py-3 capitalize text-slate-600">{cliente.tipo}</td>
                    <td className="px-4 py-3 text-slate-600">{cliente.email ?? '—'}</td>
                    <td className="px-4 py-3 text-slate-600">{cliente.telefono ?? '—'}</td>
                    <td className="max-w-xs truncate px-4 py-3 text-slate-600">
                      {cliente.direccion ?? '—'}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex flex-wrap gap-2">
                        <Link
                          to={`/pedidos?clienteId=${cliente.id}`}
                          className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                        >
                          Pedidos
                        </Link>
                        {puedeEditar && (
                          <button
                            type="button"
                            onClick={() => {
                              setClienteEnEdicion(cliente)
                              setDrawerAbierto(true)
                            }}
                            className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50"
                          >
                            Editar
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
                {datos.items.length === 0 && (
                  <tr>
                    <td colSpan={6} className="px-4 py-6 text-center text-slate-500">
                      Sin clientes para este criterio.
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

      <ClienteDrawer
        open={drawerAbierto}
        cliente={clienteEnEdicion}
        onClose={() => setDrawerAbierto(false)}
      />
    </section>
  )
}
