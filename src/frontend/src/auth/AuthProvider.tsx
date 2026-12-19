import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from 'react'

import {
  apiFetch,
  registrarManejadorSesionExpirada,
  renovarSesion,
} from '../lib/api.ts'
import { tokenStore } from '../lib/tokenStore.ts'

export interface UsuarioAutenticado {
  id: string
  nombreCompleto: string
  email: string
  empresaId: string
  roles: string[]
  activo: boolean
}

interface AuthResponse {
  accessToken: string
  expiresAt: string
  usuario: UsuarioAutenticado
}

interface AuthContextValue {
  user: UsuarioAutenticado | null
  /** Bootstrap: crea el primer Administrador solo si el sistema está vacío. */
  registerPrimerUsuario: (nombreCompleto: string, email: string, password: string) => Promise<void>
  login: (email: string, password: string) => Promise<void>
  loginGoogle: (idToken: string) => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UsuarioAutenticado | null>(null)

  const applySession = useCallback((session: AuthResponse) => {
    tokenStore.set(session.accessToken)
    setUser(session.usuario)
  }, [])

  const registerPrimerUsuario = useCallback(
    async (nombreCompleto: string, email: string, password: string) => {
      const session = await apiFetch<AuthResponse>('/api/v1/auth/register', {
        method: 'POST',
        body: JSON.stringify({ nombreCompleto, email, password }),
      })
      applySession(session)
    },
    [applySession],
  )

  const login = useCallback(
    async (email: string, password: string) => {
      const session = await apiFetch<AuthResponse>('/api/v1/auth/login', {
        method: 'POST',
        body: JSON.stringify({ email, password }),
      })
      applySession(session)
    },
    [applySession],
  )

  const loginGoogle = useCallback(
    async (idToken: string) => {
      const session = await apiFetch<AuthResponse>('/api/v1/auth/google', {
        method: 'POST',
        body: JSON.stringify({ idToken }),
      })
      applySession(session)
    },
    [applySession],
  )

  const logout = useCallback(async () => {
    try {
      await apiFetch('/api/v1/auth/logout', { method: 'POST' })
    } catch {
      // Sin sesión válida también cerramos en cliente (limpieza local).
    } finally {
      tokenStore.clear()
      setUser(null)
    }
  }, [])

  // Si el refresh muere a media sesión (api.ts no puede renovar), limpiar el
  // usuario: RequireRole redirige a /login. Nunca quedar «logueado» sin token útil.
  useEffect(() => {
    registrarManejadorSesionExpirada(() => {
      setUser(null)
    })
  }, [])

  // Al cargar: intentar renovar sesión con la cookie de refresh (si existe).
  // renovarSesion es single-flight (ver lib/api.ts), así el doble montaje de
  // StrictMode en desarrollo no rota la cookie dos veces ni revoca la cadena.
  useEffect(() => {
    let cancelled = false
    renovarSesion<AuthResponse>()
      .then((session) => {
        if (cancelled) return
        if (session) {
          applySession(session)
        } else {
          tokenStore.clear()
        }
      })
      .catch(() => {
        if (!cancelled) tokenStore.clear()
      })
    return () => {
      cancelled = true
    }
  }, [applySession])

  return (
    <AuthContext.Provider value={{ user, registerPrimerUsuario, login, loginGoogle, logout }}>
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth debe usarse dentro de <AuthProvider>')
  return ctx
}
