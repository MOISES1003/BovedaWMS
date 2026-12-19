import { apiFetch } from '../../lib/api.ts'

export interface Empresa {
  id: string
  nombre: string
  activo: boolean
}

export interface Ubicacion {
  id: string
  zonaId: string
  codigo: string
  activo: boolean
  creadoEn?: string
  actualizadoEn?: string
}

export interface Zona {
  id: string
  almacenId: string
  nombre: string
  activo: boolean
  creadoEn?: string
  actualizadoEn?: string
}

export interface Almacen {
  id: string
  empresaId: string
  codigo: string
  nombre: string
  direccion: string | null
  activo: boolean
  creadoEn?: string
  actualizadoEn?: string
}

export interface ZonaArbol extends Zona {
  ubicaciones: Ubicacion[]
}

export interface AlmacenArbol extends Omit<Almacen, 'empresaId' | 'creadoEn' | 'actualizadoEn'> {
  zonas: ZonaArbol[]
}

/** Árbol empresa → almacenes → zonas → ubicaciones (GET /estructura, spec-002). */
export interface Estructura {
  empresa: Empresa
  almacenes: AlmacenArbol[]
}

export function obtenerEstructura(): Promise<Estructura> {
  return apiFetch<Estructura>('/api/v1/estructura')
}

export function crearAlmacen(codigo: string, nombre: string, direccion: string | null) {
  return apiFetch<Almacen>('/api/v1/almacenes', {
    method: 'POST',
    body: JSON.stringify({ codigo, nombre, direccion }),
  })
}

export function editarAlmacen(
  id: string,
  datos: { codigo: string; nombre: string; direccion: string | null; activo: boolean },
) {
  return apiFetch<Almacen>(`/api/v1/almacenes/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function crearZona(almacenId: string, nombre: string) {
  return apiFetch<Zona>(`/api/v1/almacenes/${almacenId}/zonas`, {
    method: 'POST',
    body: JSON.stringify({ nombre }),
  })
}

export function editarZona(id: string, datos: { nombre: string; activo: boolean }) {
  return apiFetch<Zona>(`/api/v1/zonas/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function crearUbicacion(zonaId: string, codigo: string) {
  return apiFetch<Ubicacion>(`/api/v1/zonas/${zonaId}/ubicaciones`, {
    method: 'POST',
    body: JSON.stringify({ codigo }),
  })
}

export function editarUbicacion(id: string, datos: { codigo: string; activo: boolean }) {
  return apiFetch<Ubicacion>(`/api/v1/ubicaciones/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}
