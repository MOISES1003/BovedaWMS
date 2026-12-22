import { apiFetch } from '../../lib/api.ts'

export interface Empresa {
  id: string
  nombre: string
  activo: boolean
  /** Minutos sin actividad tras los que se cierra la sesión (ADR-0007). */
  minutosInactividadSesion: number
}

export interface Ubicacion {
  id: string
  zonaId: string
  taxonomiaPuntoId: string
  codigo: string
  nombre: string | null
  activo: boolean
  creadoEn?: string
  actualizadoEn?: string
}

export interface Zona {
  id: string
  almacenId: string
  taxonomiaZonaId: string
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
  direccion: string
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

/** Árbol empresa → almacenes → zonas / áreas → puntos de almacenaje (GET /estructura, spec-002). */
export interface Estructura {
  empresa: Empresa
  almacenes: AlmacenArbol[]
}

export interface TaxonomiaPunto {
  id: string
  codigo: string
  nombre: string | null
  activo: boolean
  creadoEn: string
  actualizadoEn: string
}

export interface TaxonomiaZona {
  id: string
  nombre: string
  activo: boolean
  creadoEn: string
  actualizadoEn: string
  puntos: TaxonomiaPunto[]
}

export interface Taxonomia {
  zonas: TaxonomiaZona[]
  puntos: TaxonomiaPunto[]
}

export function obtenerTaxonomia(): Promise<Taxonomia> {
  return apiFetch<Taxonomia>('/api/v1/taxonomia')
}

export function crearTaxonomiaZona(nombre: string): Promise<TaxonomiaZona> {
  return apiFetch<TaxonomiaZona>('/api/v1/taxonomia/zonas', {
    method: 'POST',
    body: JSON.stringify({ nombre }),
  })
}

export function editarTaxonomiaZona(
  id: string,
  datos: { nombre: string; activo: boolean },
): Promise<TaxonomiaZona> {
  return apiFetch<TaxonomiaZona>(`/api/v1/taxonomia/zonas/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function crearTaxonomiaPunto(datos: {
  codigo: string
  nombre: string | null
}): Promise<TaxonomiaPunto> {
  return apiFetch<TaxonomiaPunto>('/api/v1/taxonomia/puntos', {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function editarTaxonomiaPunto(
  id: string,
  datos: { codigo: string; nombre: string | null; activo: boolean },
): Promise<TaxonomiaPunto> {
  return apiFetch<TaxonomiaPunto>(`/api/v1/taxonomia/puntos/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function asignarPuntoAZona(zonaId: string, puntoId: string): Promise<void> {
  return apiFetch<void>(`/api/v1/taxonomia/zonas/${zonaId}/puntos`, {
    method: 'POST',
    body: JSON.stringify({ puntoId }),
  })
}

export function quitarPuntoDeZona(zonaId: string, puntoId: string): Promise<void> {
  return apiFetch<void>(`/api/v1/taxonomia/zonas/${zonaId}/puntos/${puntoId}`, {
    method: 'DELETE',
  })
}

export function obtenerEstructura(): Promise<Estructura> {
  return apiFetch<Estructura>('/api/v1/estructura')
}

export function obtenerEmpresaActual(): Promise<Empresa> {
  return apiFetch<Empresa>('/api/v1/empresa/actual')
}

export function configurarSesion(minutosInactividadSesion: number): Promise<Empresa> {
  return apiFetch<Empresa>('/api/v1/empresa/actual/sesion', {
    method: 'PUT',
    body: JSON.stringify({ minutosInactividadSesion }),
  })
}

export function crearAlmacen(codigo: string, nombre: string, direccion: string) {
  return apiFetch<Almacen>('/api/v1/almacenes', {
    method: 'POST',
    body: JSON.stringify({ codigo, nombre, direccion }),
  })
}

export function editarAlmacen(
  id: string,
  datos: { codigo: string; nombre: string; direccion: string; activo: boolean },
) {
  return apiFetch<Almacen>(`/api/v1/almacenes/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function crearZona(almacenId: string, taxonomiaZonaId: string) {
  return apiFetch<Zona>(`/api/v1/almacenes/${almacenId}/zonas`, {
    method: 'POST',
    body: JSON.stringify({ taxonomiaZonaId }),
  })
}

export function editarZona(id: string, datos: { taxonomiaZonaId: string; activo: boolean }) {
  return apiFetch<Zona>(`/api/v1/zonas/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function crearUbicacion(zonaId: string, taxonomiaPuntoId: string) {
  return apiFetch<Ubicacion>(`/api/v1/zonas/${zonaId}/ubicaciones`, {
    method: 'POST',
    body: JSON.stringify({ taxonomiaPuntoId }),
  })
}

export function editarUbicacion(
  id: string,
  datos: { taxonomiaPuntoId: string; activo: boolean },
) {
  return apiFetch<Ubicacion>(`/api/v1/ubicaciones/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}
