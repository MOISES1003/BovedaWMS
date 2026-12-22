import { apiFetch } from '../../lib/api.ts'

export interface EventoTrazabilidad {
  id: string
  pedidoId: string
  estadoAnterior: string | null
  estadoNuevo: string
  usuarioId: string
  actorRol: string
  nota: string | null
  creadoEn: string
}

export interface PagedEventos {
  items: EventoTrazabilidad[]
  total: number
  page: number
  pageSize: number
}

export interface Incidencia {
  id: string
  pedidoId: string
  tipo: string
  descripcion: string
  estado: string
  resolucion: string | null
  creadaPorId: string
  creadoEn: string
  resueltoPorId: string | null
  resueltoEn: string | null
  cerradoPorId: string | null
  cerradoEn: string | null
}

export interface PagedIncidencias {
  items: Incidencia[]
  total: number
  page: number
  pageSize: number
}

export interface TransicionPedidoRequest {
  estadoNuevo: string
  nota?: string
  motivo?: string
}

export interface CrearIncidenciaRequest {
  tipo: string
  descripcion: string
}

export interface ResolverIncidenciaRequest {
  resolucion: string
}

export interface Cliente {
  id: string
  empresaId: string
  tipo: string
  nombre: string
  email: string | null
  telefono: string | null
  direccion: string | null
  creadoEn: string
  actualizadoEn: string
}

export interface PagedClientes {
  items: Cliente[]
  total: number
  page: number
  pageSize: number
}

export interface DatosCliente {
  tipo: string
  nombre: string
  email: string | null
  telefono: string | null
  direccion: string | null
}

export interface PedidoLinea {
  id: string
  productoId: string
  productoSku: string
  productoNombre: string
  unidadMedidaId: string
  unidadMedida: string
  unidadMedidaNombre: string
  decimales: number
  cantidadMinima: number
  incremento: number
  cantidad: number
}

export interface PedidoResumen {
  id: string
  numero: string
  estado: string
  clienteId: string
  clienteNombre: string
  almacenId: string
  almacenCodigo: string
  almacenNombre: string
  direccionEntrega: string
  cantidadLineas: number
  creadoEn: string
  actualizadoEn: string
}

export interface Pedido {
  id: string
  empresaId: string
  numero: string
  estado: string
  clienteId: string
  clienteNombre: string
  almacenId: string
  almacenCodigo: string
  almacenNombre: string
  direccionEntrega: string
  ventanaEntregaInicio: string | null
  ventanaEntregaFin: string | null
  notas: string | null
  motivoCancelacion: string | null
  creadoPorId: string
  creadoEn: string
  actualizadoEn: string
  lineas: PedidoLinea[]
}

export interface PagedPedidos {
  items: PedidoResumen[]
  total: number
  page: number
  pageSize: number
}

export interface LineaPedidoDatos {
  productoId: string
  cantidad: number
}

export interface DatosPedido {
  clienteId: string
  almacenId: string
  direccionEntrega: string
  ventanaEntregaInicio: string | null
  ventanaEntregaFin: string | null
  notas: string | null
  lineas: LineaPedidoDatos[]
}

export function listarClientes(
  search = '',
  page = 1,
  pageSize = 20,
): Promise<PagedClientes> {
  const params = new URLSearchParams({
    search,
    page: String(page),
    pageSize: String(pageSize),
  })
  return apiFetch<PagedClientes>(`/api/v1/clientes?${params.toString()}`)
}

export function crearCliente(datos: DatosCliente): Promise<Cliente> {
  return apiFetch<Cliente>('/api/v1/clientes', {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function editarCliente(id: string, datos: DatosCliente): Promise<Cliente> {
  return apiFetch<Cliente>(`/api/v1/clientes/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function listarPedidos(filtros: {
  estado?: string
  almacenId?: string
  clienteId?: string
  search?: string
  page?: number
  pageSize?: number
}): Promise<PagedPedidos> {
  const params = new URLSearchParams({
    page: String(filtros.page ?? 1),
    pageSize: String(filtros.pageSize ?? 20),
  })
  if (filtros.estado) params.set('estado', filtros.estado)
  if (filtros.almacenId) params.set('almacenId', filtros.almacenId)
  if (filtros.clienteId) params.set('clienteId', filtros.clienteId)
  if (filtros.search?.trim()) params.set('search', filtros.search.trim())
  return apiFetch<PagedPedidos>(`/api/v1/pedidos?${params.toString()}`)
}

export function obtenerPedido(id: string): Promise<Pedido> {
  return apiFetch<Pedido>(`/api/v1/pedidos/${id}`)
}

export function crearPedido(datos: DatosPedido): Promise<Pedido> {
  return apiFetch<Pedido>('/api/v1/pedidos', {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function editarPedido(id: string, datos: DatosPedido): Promise<Pedido> {
  return apiFetch<Pedido>(`/api/v1/pedidos/${id}`, {
    method: 'PUT',
    body: JSON.stringify(datos),
  })
}

export function transicionarPedido(
  pedidoId: string,
  datos: TransicionPedidoRequest,
): Promise<Pedido> {
  return apiFetch<Pedido>(`/api/v1/pedidos/${pedidoId}/transiciones`, {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function obtenerEventosPedido(
  pedidoId: string,
  page = 1,
  pageSize = 50,
): Promise<PagedEventos> {
  return apiFetch<PagedEventos>(
    `/api/v1/pedidos/${pedidoId}/eventos?page=${page}&pageSize=${pageSize}`,
  )
}

export function listarIncidenciasPedido(
  pedidoId: string,
  page = 1,
  pageSize = 50,
): Promise<PagedIncidencias> {
  return apiFetch<PagedIncidencias>(
    `/api/v1/pedidos/${pedidoId}/incidencias?page=${page}&pageSize=${pageSize}`,
  )
}

export function crearIncidencia(
  pedidoId: string,
  datos: CrearIncidenciaRequest,
): Promise<Incidencia> {
  return apiFetch<Incidencia>(`/api/v1/pedidos/${pedidoId}/incidencias`, {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function resolverIncidencia(
  incidenciaId: string,
  datos: ResolverIncidenciaRequest,
): Promise<Incidencia> {
  return apiFetch<Incidencia>(`/api/v1/incidencias/${incidenciaId}/resolver`, {
    method: 'POST',
    body: JSON.stringify(datos),
  })
}

export function cerrarIncidencia(incidenciaId: string): Promise<Incidencia> {
  return apiFetch<Incidencia>(`/api/v1/incidencias/${incidenciaId}/cerrar`, {
    method: 'POST',
  })
}
