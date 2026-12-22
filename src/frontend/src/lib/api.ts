import { apiBaseUrl } from './env.ts'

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

/** Cabecera con el instante en que caduca la sesión si no hay más actividad. */
export const CABECERA_EXPIRACION = 'X-Sesion-Expira-En'

/** Endpoints de entrada: no tienen sesión previa y su 401 es credencial inválida. */
const AUTH_ANONIMAS = ['/api/v1/auth/login', '/api/v1/auth/google', '/api/v1/auth/register']

// La sesión vive en una cookie HttpOnly (ADR-0007): el frontend no guarda ni
// lee ningún token. Solo se le avisa del instante de expiración (cabecera en
// cada respuesta autenticada) y de un 401 para limpiar el usuario.
type ManejadorSesionExpirada = () => void
let manejadorSesionExpirada: ManejadorSesionExpirada | null = null

export function registrarManejadorSesionExpirada(handler: ManejadorSesionExpirada) {
  manejadorSesionExpirada = handler
}

type ManejadorExpiracion = (expiraEn: string) => void
let manejadorExpiracion: ManejadorExpiracion | null = null

export function registrarManejadorExpiracion(handler: ManejadorExpiracion) {
  manejadorExpiracion = handler
}

async function parseProblem(response: Response): Promise<ApiProblem | undefined> {
  try {
    return (await response.json()) as ApiProblem
  } catch {
    return undefined
  }
}

/**
 * Cliente HTTP de la app: la cookie HttpOnly viaja con `credentials: include`.
 * El backend renueva la sesión en cada respuesta autenticada; aquí solo se
 * propaga la nueva fecha de expiración y se reacciona a un 401.
 */
export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const esAnonima = AUTH_ANONIMAS.includes(path)
  const headers = new Headers(init?.headers)
  if (!headers.has('Content-Type')) headers.set('Content-Type', 'application/json')

  const response = await fetch(`${apiBaseUrl}${path}`, {
    credentials: 'include',
    ...init,
    headers,
  })

  const expiraEn = response.headers.get(CABECERA_EXPIRACION)
  if (expiraEn) manejadorExpiracion?.(expiraEn)

  if (response.status === 401 && !esAnonima) {
    manejadorSesionExpirada?.()
  }

  if (!response.ok) throw new ApiError(response.status, await parseProblem(response))
  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}
