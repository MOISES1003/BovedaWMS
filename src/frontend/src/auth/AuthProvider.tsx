import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { useQueryClient } from '@tanstack/react-query'

import {
  apiFetch,
  registrarManejadorExpiracion,
  registrarManejadorSesionExpirada,
} from '../lib/api.ts'

export interface UsuarioAutenticado {
  id: string
  nombreCompleto: string
  email: string
  /** `null` mientras el Administrador no ha registrado su empresa (ADR-0006). */
  empresaId: string | null
  empresaPendiente: boolean
  roles: string[]
  activo: boolean
}

export interface UnidadMedidaOnboarding {
  unidadMedidaId: string
  decimales: number
  cantidadMinima: number
  incremento: number
}

export interface DatosEmpresa {
  nombre: string
  ruc: string
  direccion: string
  telefono: string | null
  email: string | null
  unidadesMedida: UnidadMedidaOnboarding[]
}

interface SesionResponse {
  expiraEn: string
  usuario: UsuarioAutenticado
}

interface AuthContextValue {
  user: UsuarioAutenticado | null
  /** Bootstrap: crea el primer Administrador solo si el sistema está vacío. */
  registerPrimerUsuario: (nombreCompleto: string, email: string, password: string) => Promise<void>
  login: (email: string, password: string) => Promise<void>
  loginGoogle: (idToken: string) => Promise<void>
  /** Onboarding: registra la empresa del Administrador y actualiza la sesión. */
  crearEmpresa: (datos: DatosEmpresa) => Promise<void>
  logout: () => Promise<void>
  /** Cierra todas las sesiones de BovedaWMS del usuario (Google no se cierra). */
  logoutAll: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UsuarioAutenticado | null>(null)
  const queryClient = useQueryClient()

  // La fecha de expiración y el temporizador viven en refs: actualizar la
  // sesión en cada respuesta no debe re-renderizar toda la app.
  const expiraRef = useRef<number | null>(null)
  const timerRef = useRef<number | undefined>(undefined)

  const cerrarSesionLocal = useCallback(() => {
    window.clearTimeout(timerRef.current)
    expiraRef.current = null
    setUser(null)
    // Sin sesión no debe quedar caché de datos del usuario anterior.
    queryClient.clear()
  }, [queryClient])

  /**
   * Revisa la fecha ABSOLUTA de expiración contra el reloj. Aunque el
   * navegador congele los temporizadores en segundo plano, al volver a la
   * pestaña (focus/visibilitychange/pageshow) se compara de nuevo y se cierra
   * si ya venció; nunca se confía solo en que el timeout haya corrido.
   */
  const programarRevision = useCallback(() => {
    window.clearTimeout(timerRef.current)
    const deadline = expiraRef.current
    if (deadline === null) return

    const restante = deadline - Date.now()
    if (restante <= 0) {
      cerrarSesionLocal()
      return
    }
    timerRef.current = window.setTimeout(programarRevision, Math.min(restante, 30_000))
  }, [cerrarSesionLocal])

  const aplicarExpiracion = useCallback(
    (valor: string | null | undefined) => {
      if (!valor) {
        window.clearTimeout(timerRef.current)
        expiraRef.current = null
        return
      }
      const ms = Date.parse(valor)
      if (!Number.isFinite(ms)) return
      expiraRef.current = ms
      programarRevision()
    },
    [programarRevision],
  )

  const aplicarSesion = useCallback(
    (sesion: SesionResponse) => {
      setUser(sesion.usuario)
      aplicarExpiracion(sesion.expiraEn)
    },
    [aplicarExpiracion],
  )

  const registerPrimerUsuario = useCallback(
    async (nombreCompleto: string, email: string, password: string) => {
      const sesion = await apiFetch<SesionResponse>('/api/v1/auth/register', {
        method: 'POST',
        body: JSON.stringify({ nombreCompleto, email, password }),
      })
      aplicarSesion(sesion)
    },
    [aplicarSesion],
  )

  const login = useCallback(
    async (email: string, password: string) => {
      const sesion = await apiFetch<SesionResponse>('/api/v1/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password }),
      })
      aplicarSesion(sesion)
    },
    [aplicarSesion],
  )

  const loginGoogle = useCallback(
    async (idToken: string) => {
      const sesion = await apiFetch<SesionResponse>('/api/v1/auth/google', {
        method: 'POST',
        body: JSON.stringify({ idToken }),
      })
      aplicarSesion(sesion)
    },
    [aplicarSesion],
  )

  const crearEmpresa = useCallback(
    async (datos: DatosEmpresa) => {
      await apiFetch('/api/v1/empresa', {
        method: 'POST',
        body: JSON.stringify(datos),
      })
      // El alta ya reemite la cookie con `empresaId`; /auth/me actualiza el
      // usuario del contexto (empresaPendiente -> false) y la expiración.
      const sesion = await apiFetch<SesionResponse>('/api/v1/auth/me')
      aplicarSesion(sesion)
    },
    [aplicarSesion],
  )

  const logout = useCallback(async () => {
    try {
      await apiFetch('/api/v1/auth/logout', { method: 'POST' })
    } catch {
      // Sin sesión válida también cerramos en cliente.
    } finally {
      cerrarSesionLocal()
    }
  }, [cerrarSesionLocal])

  const logoutAll = useCallback(async () => {
    try {
      await apiFetch('/api/v1/auth/logout-all', { method: 'POST' })
    } catch {
      // La sesión local se limpia igualmente.
    } finally {
      cerrarSesionLocal()
    }
  }, [cerrarSesionLocal])

  // Avisos desde el cliente HTTP: nueva expiración o sesión muerta (401).
  useEffect(() => {
    registrarManejadorSesionExpirada(cerrarSesionLocal)
    registrarManejadorExpiracion((valor) => aplicarExpiracion(valor))
  }, [cerrarSesionLocal, aplicarExpiracion])

  // Al volver a la pestaña se reevalúa la fecha absoluta (el timer pudo
  // quedar congelado mientras estaba en segundo plano).
  useEffect(() => {
    const alVolver = () => programarRevision()
    document.addEventListener('visibilitychange', alVolver)
    window.addEventListener('focus', alVolver)
    window.addEventListener('pageshow', alVolver)
    return () => {
      document.removeEventListener('visibilitychange', alVolver)
      window.removeEventListener('focus', alVolver)
      window.removeEventListener('pageshow', alVolver)
      window.clearTimeout(timerRef.current)
    }
  }, [programarRevision])

  // Bootstrap: pregunta por la cookie de sesión. Un 401 es lo esperado sin sesión.
  useEffect(() => {
    let cancelled = false
    apiFetch<SesionResponse>('/api/v1/auth/me')
      .then((sesion) => {
        if (!cancelled) aplicarSesion(sesion)
      })
      .catch(() => {
        if (!cancelled) cerrarSesionLocal()
      })
    return () => {
      cancelled = true
    }
  }, [aplicarSesion, cerrarSesionLocal])

  return (
    <AuthContext.Provider
      value={{
        user,
        registerPrimerUsuario,
        login,
        loginGoogle,
        crearEmpresa,
        logout,
        logoutAll,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth debe usarse dentro de <AuthProvider>')
  return ctx
}
