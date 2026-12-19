import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { useAuth, type UsuarioAutenticado } from '../../../auth/AuthProvider.tsx'
import { Drawer } from '../../../components/ui/Drawer.tsx'
import { ApiError, apiFetch } from '../../../lib/api.ts'

interface PagedUsuarios {
  items: UsuarioAutenticado[]
  total: number
  page: number
  pageSize: number
}

const ROLES = ['Administrador', 'Supervisor', 'Operario', 'Cliente', 'Transportista']

/** Administración de usuarios (spec-001, CA-08): alta en drawer lateral, acciones con alerta tipo SweetAlert. */
export function AdminUsuariosPage() {
  const { user } = useAuth()
  const queryClient = useQueryClient()

  const [search, setSearch] = useState('')
  const [drawerOpen, setDrawerOpen] = useState(false)
  const [nombre, setNombre] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [rol, setRol] = useState('Operario')
  const [formError, setFormError] = useState<string | null>(null)

  const usuariosQuery = useQuery({
    queryKey: ['admin-usuarios', search],
    queryFn: () =>
      apiFetch<PagedUsuarios>(
        `/api/v1/admin/usuarios?search=${encodeURIComponent(search)}&page=1&pageSize=20`,
      ),
  })

  const invalidate = () =>
    queryClient.invalidateQueries({ queryKey: ['admin-usuarios'] })

  const crearMutation = useMutation({
    mutationFn: () =>
      apiFetch('/api/v1/admin/usuarios', {
        method: 'POST',
        body: JSON.stringify({ nombreCompleto: nombre, email, password, rol, empresaId: null }),
      }),
    onSuccess: async () => {
      setDrawerOpen(false)
      setNombre('')
      setEmail('')
      setPassword('')
      setFormError(null)
      await invalidate()
      await Swal.fire({
        icon: 'success',
        title: 'Usuario creado',
        timer: 2000,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      setFormError(err instanceof ApiError ? err.message : 'No se pudo crear el usuario.')
    },
  })

  const deshabilitarMutation = useMutation({
    mutationFn: (id: string) =>
      apiFetch(`/api/v1/admin/usuarios/${id}/deshabilitar`, { method: 'POST' }),
    onSuccess: async () => {
      await invalidate()
      await Swal.fire({ icon: 'success', title: 'Usuario deshabilitado', timer: 2000, showConfirmButton: false })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo deshabilitar',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const restablecerMutation = useMutation({
    mutationFn: ({ id, nuevaPassword }: { id: string; nuevaPassword: string }) =>
      apiFetch(`/api/v1/admin/usuarios/${id}/restablecer-password`, {
        method: 'POST',
        body: JSON.stringify({ nuevaPassword }),
      }),
    onSuccess: async () => {
      await Swal.fire({
        icon: 'success',
        title: 'Contraseña restablecida',
        text: 'El usuario deberá cerrar sesión en sus dispositivos.',
        timer: 2500,
        showConfirmButton: false,
      })
    },
    onError: (err) => {
      void Swal.fire({
        icon: 'error',
        title: 'No se pudo restablecer',
        text: err instanceof ApiError ? err.message : undefined,
      })
    },
  })

  const handleCrear = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    crearMutation.mutate()
  }

  const handleDeshabilitar = async (target: UsuarioAutenticado) => {
    const result = await Swal.fire({
      icon: 'warning',
      title: '¿Deshabilitar este usuario?',
      text: `${target.nombreCompleto} (${target.email}) no podrá iniciar sesión y sus sesiones se cerrarán.`,
      showCancelButton: true,
      confirmButtonText: 'Sí, deshabilitar',
      cancelButtonText: 'Cancelar',
      confirmButtonColor: '#dc2626',
      focusCancel: true,
    })
    if (result.isConfirmed) deshabilitarMutation.mutate(target.id)
  }

  const handleRestablecer = async (target: UsuarioAutenticado) => {
    const result = await Swal.fire({
      title: 'Restablecer contraseña',
      text: `Nueva contraseña para ${target.email}. Sus sesiones actuales se cerrarán.`,
      input: 'password',
      inputPlaceholder: 'Nueva contraseña',
      showCancelButton: true,
      confirmButtonText: 'Restablecer',
      cancelButtonText: 'Cancelar',
      inputValidator: (value) =>
        !value || value.length < 6 ? 'Escribe una contraseña de al menos 6 caracteres.' : undefined,
    })
    if (result.isConfirmed && result.value) {
      restablecerMutation.mutate({ id: target.id, nuevaPassword: result.value })
    }
  }

  return (
    <section className="mx-auto max-w-6xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Usuarios</h1>
          <p className="mt-1 text-sm text-slate-500">
            Cuentas de tu empresa. {user ? `Sesión: ${user.nombreCompleto}` : ''}
          </p>
        </div>
        <button
          type="button"
          onClick={() => setDrawerOpen(true)}
          className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
        >
          Nuevo usuario
        </button>
      </div>

      <div className="mt-5">
        <input
          type="search"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          placeholder="Buscar por nombre o correo…"
          className="w-full max-w-sm rounded-md border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
        />
      </div>

      {usuariosQuery.isLoading && <p className="mt-6 text-sm text-slate-500">Cargando…</p>}
      {usuariosQuery.isError && (
        <p className="mt-6 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
          {usuariosQuery.error instanceof ApiError
            ? usuariosQuery.error.message
            : 'No se pudieron cargar los usuarios.'}
        </p>
      )}

      {usuariosQuery.data && (
        <div className="mt-4 overflow-x-auto rounded-lg border border-slate-200 bg-white">
          <table className="min-w-full text-sm">
            <thead className="border-b border-slate-200 bg-slate-50 text-left text-slate-500">
              <tr>
                <th className="px-4 py-3 font-medium">Nombre</th>
                <th className="px-4 py-3 font-medium">Correo</th>
                <th className="px-4 py-3 font-medium">Rol</th>
                <th className="px-4 py-3 font-medium">Estado</th>
                <th className="px-4 py-3 font-medium">Acciones</th>
              </tr>
            </thead>
            <tbody>
              {usuariosQuery.data.items.map((u) => (
                <tr key={u.id} className="border-b border-slate-100 last:border-0">
                  <td className="px-4 py-3 font-medium text-slate-900">{u.nombreCompleto}</td>
                  <td className="px-4 py-3 text-slate-600">{u.email}</td>
                  <td className="px-4 py-3 text-slate-600">{u.roles.join(', ')}</td>
                  <td className="px-4 py-3">
                    {u.activo ? (
                      <span className="rounded-full bg-green-100 px-2.5 py-0.5 text-xs font-medium text-green-700">
                        Activo
                      </span>
                    ) : (
                      <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-medium text-slate-600">
                        Deshabilitado
                      </span>
                    )}
                  </td>
                  <td className="px-4 py-3">
                    <div className="flex gap-2">
                      <button
                        type="button"
                        disabled={!u.activo}
                        onClick={() => void handleRestablecer(u)}
                        className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-700 hover:bg-slate-50 disabled:opacity-40"
                      >
                        Restablecer contraseña
                      </button>
                      <button
                        type="button"
                        disabled={!u.activo}
                        onClick={() => void handleDeshabilitar(u)}
                        className="rounded-md border border-red-300 px-2.5 py-1 text-xs font-medium text-red-700 hover:bg-red-50 disabled:opacity-40"
                      >
                        Deshabilitar
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
              {usuariosQuery.data.items.length === 0 && (
                <tr>
                  <td colSpan={5} className="px-4 py-6 text-center text-slate-500">
                    Sin usuarios para este criterio.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      <Drawer open={drawerOpen} title="Nuevo usuario" onClose={() => setDrawerOpen(false)}>
        <form onSubmit={handleCrear} className="space-y-4">
          {formError && (
            <p role="alert" className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
              {formError}
            </p>
          )}
          <div>
            <label htmlFor="nombre" className="block text-sm font-medium text-slate-700">Nombre completo</label>
            <input
              id="nombre" required value={nombre} onChange={(e) => setNombre(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
          </div>
          <div>
            <label htmlFor="email-nuevo" className="block text-sm font-medium text-slate-700">Correo electrónico</label>
            <input
              id="email-nuevo" type="email" required value={email} onChange={(e) => setEmail(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
              placeholder="persona@empresa.com"
            />
          </div>
          <div>
            <label htmlFor="password-nueva" className="block text-sm font-medium text-slate-700">Contraseña inicial</label>
            <input
              id="password-nueva" type="password" required minLength={6} value={password}
              onChange={(e) => setPassword(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            />
            <p className="mt-1 text-xs text-slate-400">Mínimo 6 caracteres; el usuario podrá pedir cambio al Administrador.</p>
          </div>
          <div>
            <label htmlFor="rol" className="block text-sm font-medium text-slate-700">Rol</label>
            <select
              id="rol" value={rol} onChange={(e) => setRol(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
            >
              {ROLES.map((r) => (
                <option key={r} value={r}>{r}</option>
              ))}
            </select>
          </div>
          <div className="flex justify-end gap-2 pt-2">
            <button
              type="button" onClick={() => setDrawerOpen(false)}
              className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
            >
              Cancelar
            </button>
            <button
              type="submit" disabled={crearMutation.isPending}
              className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
            >
              {crearMutation.isPending ? 'Creando…' : 'Crear usuario'}
            </button>
          </div>
        </form>
      </Drawer>
    </section>
  )
}
