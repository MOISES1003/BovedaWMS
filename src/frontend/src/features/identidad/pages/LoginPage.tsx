import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import Swal from 'sweetalert2'

import { useAuth } from '../../../auth/AuthProvider.tsx'
import { ApiError } from '../../../lib/api.ts'

interface GoogleCredentialResponse {
  credential: string
}

interface GoogleIdentity {
  initialize: (config: {
    client_id: string
    callback: (response: GoogleCredentialResponse) => void
  }) => void
  renderButton: (parent: HTMLElement, options: Record<string, unknown>) => void
}

/** GIS expone su API en `window.google.accounts.id` (no en `window.google.id`). */
interface GoogleAccounts {
  accounts: {
    id: GoogleIdentity
  }
}

declare global {
  interface Window {
    google?: GoogleAccounts
  }
}

const GIS_SRC = 'https://accounts.google.com/gsi/client'

/**
 * Carga GIS una sola vez por página y resuelve cuando
 * `window.google.accounts.id` está realmente disponible. El namespace
 * `window.google` puede aparecer antes que `accounts.id`, así que no basta
 * con que exista el objeto. Si el script no carga (red, bloqueador),
 * resuelve `false` a los 8 s y la pantalla muestra el fallback. El doble
 * montaje de StrictMode comparte la misma promesa.
 */
let gisCargando: Promise<boolean> | null = null
let gisInicializado = false

function cargarGis(): Promise<boolean> {
  gisCargando ??= (async () => {
    if (!document.querySelector(`script[src="${GIS_SRC}"]`)) {
      const script = document.createElement('script')
      script.src = GIS_SRC
      script.async = true
      document.head.appendChild(script)
    }

    const inicio = Date.now()
    while (Date.now() - inicio < 8000) {
      if (window.google?.accounts?.id) return true
      await new Promise((resolve) => setTimeout(resolve, 100))
    }
    return Boolean(window.google?.accounts?.id)
  })().then((ok) => {
    // Si falló se permite reintentar en el próximo montaje; si cargó, se cachea.
    if (!ok) gisCargando = null
    return ok
  })
  return gisCargando
}

/**
 * Login (spec-001, ADR-0007): correo/contraseña o Google (ID token vía GIS).
 * El backend deja el JWT en una cookie HttpOnly; el frontend no guarda tokens.
 * Errores junto al formulario.
 */
export function LoginPage() {
  const { user, registerPrimerUsuario, login, loginGoogle } = useAuth()
  const navigate = useNavigate()
  const googleButtonRef = useRef<HTMLDivElement>(null)

  const [modo, setModo] = useState<'login' | 'registro'>('login')
  /** null = cargando/con cliente id; false = GIS no disponible (fallback visible). */
  const [gisDisponible, setGisDisponible] = useState<boolean | null>(null)
  const [nombre, setNombre] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)

  const googleClientId = import.meta.env.VITE_GOOGLE_CLIENT_ID as string | undefined

  const handleGoogleCredential = async (idToken: string) => {
    setError(null)
    setLoading(true)
    try {
      await loginGoogle(idToken)
      navigate('/', { replace: true })
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'No se pudo iniciar sesión con Google.')
    } finally {
      setLoading(false)
    }
  }

  // Carga Google Identity Services y pinta su botón (si hay client id).
  useEffect(() => {
    if (!googleClientId) return
    let cancelled = false

    void (async () => {
      const ok = await cargarGis()
      if (cancelled) return
      const gis = window.google?.accounts?.id
      if (!ok || !gis || !googleButtonRef.current) {
        setGisDisponible(false)
        return
      }
      try {
        if (!gisInicializado) {
          gis.initialize({
            client_id: googleClientId,
            callback: (response) => {
              void handleGoogleCredential(response.credential)
            },
          })
          gisInicializado = true
        }
        googleButtonRef.current.replaceChildren()
        gis.renderButton(googleButtonRef.current, {
          theme: 'outline',
          size: 'large',
          width: 320,
        })
        setGisDisponible(true)
      } catch {
        // Un fallo de GIS nunca debe tumbar el login: queda el fallback.
        setGisDisponible(false)
      }
    })()

    return () => {
      cancelled = true
    }
    // handleGoogleCredential se captura una vez (refs de sesión/navegación estables).
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [googleClientId])

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setLoading(true)
    try {
      if (modo === 'registro') {
        await registerPrimerUsuario(nombre.trim(), email.trim(), password)
      } else {
        await login(email.trim(), password)
      }
      navigate('/', { replace: true })
    } catch (err) {
      setError(
        err instanceof ApiError
          ? err.message
          : modo === 'registro'
            ? 'No se pudo crear la primera cuenta.'
            : 'No se pudo iniciar sesión.',
      )
    } finally {
      setLoading(false)
    }
  }

  const handleGoogleNoDisponible = () => {
    void Swal.fire({
      icon: 'warning',
      title: googleClientId ? 'Google no disponible' : 'Google no configurado',
      text: googleClientId
        ? 'No se pudo cargar el inicio de sesión con Google (red o bloqueador). Prueba con correo y contraseña.'
        : 'Falta VITE_GOOGLE_CLIENT_ID en el entorno del frontend (ver .env.example).',
      confirmButtonText: 'Entendido',
    })
  }

  if (user) return <Navigate to="/" replace />

  return (
    <main className="flex min-h-screen items-center justify-center px-4">
      <section className="w-full max-w-sm rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
        <h1 className="text-xl font-semibold text-slate-900">BovedaWMS</h1>
        <p className="mt-1 text-sm text-slate-500">
          {modo === 'registro'
            ? 'Crea la primera cuenta: serás el Administrador del sistema.'
            : 'Inicia sesión para continuar.'}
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
          {modo === 'registro' && (
            <div>
              <label htmlFor="nombre" className="block text-sm font-medium text-slate-700">
                Nombre completo
              </label>
              <input
                id="nombre"
                type="text"
                autoComplete="name"
                required
                value={nombre}
                disabled={loading}
                onChange={(e) => setNombre(e.target.value)}
                className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:opacity-60"
                placeholder="Tu nombre"
              />
            </div>
          )}
          <div>
            <label htmlFor="email" className="block text-sm font-medium text-slate-700">
              Correo electrónico
            </label>
            <input
              id="email"
              type="email"
              autoComplete="email"
              required
              value={email}
              disabled={loading}
              onChange={(e) => setEmail(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:opacity-60"
              placeholder="tu@empresa.com"
            />
          </div>
          <div>
            <label htmlFor="password" className="block text-sm font-medium text-slate-700">
              Contraseña
            </label>
            <input
              id="password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              disabled={loading}
              onChange={(e) => setPassword(e.target.value)}
              className="mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:opacity-60"
              placeholder="••••••••"
            />
            {modo === 'registro' && (
              <p className="mt-1 text-xs text-slate-400">
                Mínimo 6 caracteres, con mayúscula, minúscula, número y símbolo.
              </p>
            )}
          </div>
          <button
            type="submit"
            disabled={loading}
            className="w-full rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
          >
            {loading
              ? 'Procesando…'
              : modo === 'registro'
                ? 'Crear mi cuenta de Administrador'
                : 'Iniciar sesión'}
          </button>
        </form>

        <div className="my-4 flex items-center gap-3 text-xs text-slate-400">
          <span className="h-px flex-1 bg-slate-200" /> o{' '}
          <span className="h-px flex-1 bg-slate-200" />
        </div>

        {googleClientId && gisDisponible !== false ? (
          <div ref={googleButtonRef} className="flex justify-center" />
        ) : (
          <button
            type="button"
            onClick={handleGoogleNoDisponible}
            className="w-full rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Continuar con Google
          </button>
        )}

        <p className="mt-4 text-center text-xs text-slate-400">
          {modo === 'login' ? (
            <>
              ¿Eres el primer usuario?{' '}
              <button
                type="button"
                onClick={() => { setModo('registro'); setError(null) }}
                className="font-medium text-indigo-600 hover:text-indigo-500"
              >
                Crea tu cuenta de Administrador
              </button>
            </>
          ) : (
            <>
              ¿Ya tienes cuenta?{' '}
              <button
                type="button"
                onClick={() => { setModo('login'); setError(null) }}
                className="font-medium text-indigo-600 hover:text-indigo-500"
              >
                Iniciar sesión
              </button>
            </>
          )}
        </p>
      </section>
    </main>
  )
}
