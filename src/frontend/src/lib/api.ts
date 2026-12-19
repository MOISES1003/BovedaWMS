import { apiBaseUrl } from './env.ts'
import { tokenStore } from './tokenStore.ts'

export interface ApiProblem {
  title?: string
  detail?: string
  code?: string
  status?: number
  traceId?: string
}

export class ApiError extends Error {
  readonly status: number
  readonly code?: string

  constructor(status: number, problem?: ApiProblem) {
    super(problem?.detail ?? problem?.title ?? `HTTP ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.code = problem?.code
  }
}

const AUTH_PATHS = ['/api/v1/auth/login', '/api/v1/auth/google', '/api/v1/auth/refresh']

/** Margen para renovar proactivamente: si al token le quedan ≤2 min, se renueva antes de consultar. */
const MARGEN_RENOVACION_MS = 2 * 60 * 1000

interface RefreshResponse {
  accessToken: string
  [key: string]: unknown
}

// --- Refresh single-flight -------------------------------------------------
// Todas las renovaciones concurrentes comparten UNA promesa: el backend rota
// la cookie en cada refresh, así que dos refresh en paralelo con la misma
// cookie hacen que el segundo parezca reúso y revoque la cadena (spec-001 CA-04).
let refreshEnCurso: Promise<RefreshResponse | null> | null = null

function ejecutarRefresh(): Promise<RefreshResponse | null> {
  refreshEnCurso ??= (async () => {
    try {
      const response = await fetch(`${apiBaseUrl}/api/v1/auth/refresh`, {
        method: 'POST',
        credentials: 'include',
      })
      if (!response.ok) return null
      return (await response.json()) as RefreshResponse
    } catch {
      return null
    } finally {
      refreshEnCurso = null
    }
  })()
  return refreshEnCurso
}

/**
 * Renueva la sesión con la cookie HttpOnly (bootstrap al cargar y renovaciones).
 * Segura ante montajes dobles (StrictMode): las llamadas concurrentes comparten
 * la misma petición. Devuelve la respuesta completa o null si no hay sesión.
 */
export async function renovarSesion<T>(): Promise<T | null> {
  const data = await ejecutarRefresh()
  if (!data) return null
  tokenStore.set(data.accessToken)
  return data as T
}

async function tryRefresh(): Promise<boolean> {
  const data = await ejecutarRefresh()
  if (!data) return false
  tokenStore.set(data.accessToken)
  return true
}

// --- Sesión expirada --------------------------------------------------------
// api.ts no conoce React: AuthProvider registra quién limpia la sesión
// (usuario -> null -> RequireRole redirige a /login).
type ManejadorSesionExpirada = () => void
let manejadorSesionExpirada: ManejadorSesionExpirada | null = null

export function registrarManejadorSesionExpirada(handler: ManejadorSesionExpirada) {
  manejadorSesionExpirada = handler
}

function notificarSesionExpirada() {
  tokenStore.clear()
  manejadorSesionExpirada?.()
}

/** ¿Al token (JWT) le quedan ≤2 min de vida? Lee `exp` sin verificar la firma (solo en cliente). */
function tokenPorCaducar(token: string | null): boolean {
  if (!token) return false
  try {
    const payload = token.split('.')[1]
    if (!payload) return false
    const base64 = payload.replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64 + '='.repeat((4 - (base64.length % 4)) % 4)
    const claims = JSON.parse(atob(padded)) as { exp?: unknown }
    return typeof claims.exp === 'number' && claims.exp * 1000 - Date.now() <= MARGEN_RENOVACION_MS
  } catch {
    return false
  }
}

async function parseProblem(response: Response): Promise<ApiProblem | undefined> {
  try {
    return (await response.json()) as ApiProblem
  } catch {
    return undefined
  }
}

async function request<T>(path: string, init: RequestInit | undefined, isRetry: boolean): Promise<T> {
  const esAuth = AUTH_PATHS.includes(path)

  // Renovación proactiva (spec-001 corregida 2026-12-18): si el token está por
  // caducar, se renueva ANTES de consultar — la consulta ni pasa por un 401.
  if (!esAuth && tokenPorCaducar(tokenStore.get())) {
    await tryRefresh()
  }

  const headers = new Headers(init?.headers)
  if (!headers.has('Content-Type')) headers.set('Content-Type', 'application/json')
  const token = tokenStore.get()
  if (token) headers.set('Authorization', `Bearer ${token}`)

  const response = await fetch(`${apiBaseUrl}${path}`, {
    credentials: 'include',
    ...init,
    headers,
  })

  if (response.status === 401 && !esAuth) {
    // Ante 401 (token caducado): un solo refresh compartido + reintento.
    if (!isRetry && (await tryRefresh())) {
      return request<T>(path, init, true)
    }
    // El refresh no pudo renovar: la sesión está muerta. Limpiarla y salir al login
    // en vez de dejar la UI «logueada» con un token inservible.
    notificarSesionExpirada()
  }

  if (!response.ok) throw new ApiError(response.status, await parseProblem(response))
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

/** Cliente HTTP de la app: JWT en memoria + refresh automático una vez ante 401. */
export function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  return request<T>(path, init, false)
}
