import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'

import { useAuth } from '../auth/AuthProvider.tsx'
import { obtenerEstructura } from '../features/almacen/api.ts'

const MODULOS_PROXIMOS = ['Pedidos', 'Inventario', 'Productos']
const ALMACEN_ACTUAL_KEY = 'bovedawms.almacenActualId'

/**
 * Selector de almacén de la topbar (spec-002): contexto de trabajo sobre
 * los almacenes activos de la empresa; se persiste como preferencia local.
 */
function SelectorAlmacen() {
  const [almacenActualId, setAlmacenActualId] = useState<string | null>(() =>
    localStorage.getItem(ALMACEN_ACTUAL_KEY),
  )
  const estructuraQuery = useQuery({
    queryKey: ['estructura'],
    queryFn: obtenerEstructura,
  })
  const activos = (estructuraQuery.data?.almacenes ?? []).filter((a) => a.activo)
  const vigente =
    activos.find((a) => a.id === almacenActualId) ?? activos[0]

  const nombreEmpresa = estructuraQuery.data?.empresa.nombre

  if (estructuraQuery.isLoading) {
    return <span className="text-sm text-slate-400">Cargando almacenes…</span>
  }
  if (activos.length === 0) {
    return (
      <span className="text-sm text-slate-500">
        {nombreEmpresa ? `${nombreEmpresa} · ` : ''}Sin almacenes activos
      </span>
    )
  }

  return (
    <span className="flex flex-wrap items-center gap-2">
      {nombreEmpresa && <span className="text-sm font-medium text-slate-600">{nombreEmpresa}</span>}
      <label htmlFor="almacen-actual" className="text-sm text-slate-500">
        Almacén
      </label>
      <select
        id="almacen-actual"
        value={vigente.id}
        onChange={(e) => {
          setAlmacenActualId(e.target.value)
          localStorage.setItem(ALMACEN_ACTUAL_KEY, e.target.value)
        }}
        className="rounded-md border border-slate-300 bg-white px-2 py-1.5 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
      >
        {activos.map((a) => (
          <option key={a.id} value={a.id}>
            {a.codigo} · {a.nombre}
          </option>
        ))}
      </select>
    </span>
  )
}

/** Shell interno: sidebar de módulos + sesión actual en la topbar. */
export function AppShell() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = async () => {
    await logout()
    navigate('/login', { replace: true })
  }

  return (
    <div className="flex min-h-screen">
      <aside className="flex w-60 shrink-0 flex-col bg-slate-900 text-slate-200">
        <div className="border-b border-slate-800 px-5 py-4">
          <p className="text-lg font-semibold text-white">BovedaWMS</p>
          <p className="text-xs text-slate-400">Logística y trazabilidad</p>
        </div>
        <nav className="flex flex-col gap-1 px-3 py-4 text-sm">
          <NavLink
            to="/"
            className={({ isActive }) =>
              `rounded-md px-3 py-2 ${isActive ? 'bg-slate-800 text-white' : 'hover:bg-slate-800'}`
            }
          >
            Panel
          </NavLink>
          <NavLink
            to="/almacenes"
            className={({ isActive }) =>
              `rounded-md px-3 py-2 ${isActive ? 'bg-slate-800 text-white' : 'hover:bg-slate-800'}`
            }
          >
            Almacenes
          </NavLink>
          {MODULOS_PROXIMOS.map((modulo) => (
            <span
              key={modulo}
              className="flex items-center justify-between rounded-md px-3 py-2 text-slate-400"
              title="Se implementa en su spec (ver carpeta specs/)"
            >
              {modulo}
              <span className="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] text-slate-400">
                spec
              </span>
            </span>
          ))}
          {user?.roles.includes('Administrador') && (
            <NavLink
              to="/admin/usuarios"
              className={({ isActive }) =>
                `rounded-md px-3 py-2 ${isActive ? 'bg-slate-800 text-white' : 'hover:bg-slate-800'}`
              }
            >
              Usuarios
            </NavLink>
          )}
        </nav>
        <div className="mt-auto px-5 py-4 text-xs text-slate-400">
          <p className="font-medium text-slate-200">{user?.nombreCompleto}</p>
          <p>{user?.roles.join(', ')}</p>
          <button
            type="button"
            onClick={() => void handleLogout()}
            className="mt-2 rounded-md border border-slate-700 px-3 py-1.5 text-xs text-slate-200 hover:bg-slate-800"
          >
            Cerrar sesión
          </button>
        </div>
      </aside>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 bg-white px-6 py-3">
          <SelectorAlmacen />
          <p className="text-sm text-slate-500">
            {user ? user.email : ''}
          </p>
        </header>
        <main className="flex-1 p-6">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
