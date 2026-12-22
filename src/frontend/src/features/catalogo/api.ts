import { apiFetch } from '../../lib/api.ts'

export interface UnidadMedidaMaestra {
  id: string
  codigo: string
  nombre: string
  descripcion: string
  admiteDecimales: boolean
  decimalesSugeridos: number
  cantidadMinimaSugerida: number
  incrementoSugerido: number
}

export interface UnidadMedidaEmpresa {
  unidadMedidaId: string
  codigo: string
  nombre: string
  descripcion: string
  admiteDecimales: boolean
  decimales: number
  cantidadMinima: number
  incremento: number
  activo: boolean
  decimalesSugeridos: number
  cantidadMinimaSugerida: number
  incrementoSugerido: number
  actualizadoEn: string | null
}

export interface ConfigurarUnidadDatos {
  decimales: number
  cantidadMinima: number
  incremento: number
  activo?: boolean | null
}

export interface Producto {
  id: string
  empresaId: string
  sku: string
  nombre: string
  descripcion: string | null
  unidadMedidaId: string
  unidadMedida: string
  unidadMedidaNombre: string
  decimales: number
  cantidadMinima: number
  incremento: number
  codigoBarras: string | null
  requiereLote: boolean
  activo: boolean
  creadoEn: string
  actualizadoEn: string
}

export interface Lote {
  id: string
  empresaId: string
  productoId: string
  codigo: string
  fechaElaboracion: string | null
  fechaVencimiento: string | null
  activo: boolean
  creadoEn: string
  actualizadoEn: string
}

export interface PagedProductos {
  items: Producto[]
  total: number
  page: number
  pageSize: number
}

export interface DatosProducto {
  sku: string
  nombre: string
  descripcion: string | null
  unidadMedidaId: string
  codigoBarras: string | null
  requiereLote: boolean
  activo?: boolean
}

export interface DatosLote {
  codigo: string
  fechaElaboracion: string | null
  fechaVencimiento: string | null
  activo?: boolean
}

export function listarUnidadesMaestras(): Promise<UnidadMedidaMaestra[]> {
  return apiFetch<UnidadMedidaMaestra[]>('/api/v1/unidades-medida/maestras')
}

/** Unidades configuradas por la empresa del token (incluye inactivas). */
export function listarUnidadesEmpresa(): Promise<UnidadMedidaEmpresa[]> {
  return apiFetch<UnidadMedidaEmpresa[]>('/api/v1/unidades-medida')
}

export function configurarUnidad(
  unidadMedidaId: string,
  datos: ConfigurarUnidadDatos,
): Promise<UnidadMedidaEmpresa> {
  return apiFetch<UnidadMedidaEmpresa>(`/api/v1/unidades-medida/${unidadMedidaId}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function listarProductos(
  search: string,
  page = 1,
  pageSize = 20,
  activo?: boolean,
): Promise<PagedProductos> {
  const params = new URLSearchParams({
    search,
    page: String(page),
    pageSize: String(pageSize),
  })
  if (activo !== undefined) params.set('activo', String(activo))
  return apiFetch<PagedProductos>(`/api/v1/productos?${params.toString()}`)
}

/** Búsqueda rápida para formularios: solo productos activos, top 20 (spec-003, CA-04). */
export function buscarProductos(q: string, limite = 20): Promise<Producto[]> {
  const params = new URLSearchParams({ q, limite: String(limite) })
  return apiFetch<Producto[]>(`/api/v1/productos/buscar?${params.toString()}`)
}

export function crearProducto(datos: DatosProducto): Promise<Producto> {
  return apiFetch<Producto>('/api/v1/productos', {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function editarProducto(
  id: string,
  datos: DatosProducto & { activo: boolean },
): Promise<Producto> {
  return apiFetch<Producto>(`/api/v1/productos/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function listarLotes(productoId: string): Promise<Lote[]> {
  return apiFetch<Lote[]>(`/api/v1/productos/${productoId}/lotes`)
}

export function crearLote(productoId: string, datos: DatosLote): Promise<Lote> {
  return apiFetch<Lote>(`/api/v1/productos/${productoId}/lotes`, {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function editarLote(
  id: string,
  datos: DatosLote & { activo: boolean },
): Promise<Lote> {
  return apiFetch<Lote>(`/api/v1/lotes/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}
