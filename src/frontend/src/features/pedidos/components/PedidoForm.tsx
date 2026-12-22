import { useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'
import { Link } from 'react-router-dom'

import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { ApiError } from '../../../lib/api.ts'
import { obtenerEstructura } from '../../almacen/api.ts'
import { BuscadorProducto } from '../../catalogo/components/BuscadorProducto.tsx'
import type { Producto } from '../../catalogo/api.ts'
import {
  crearPedido,
  editarPedido,
  listarClientes,
  type DatosPedido,
  type Pedido,
} from '../api.ts'
import { ClienteDrawer } from './ClienteDrawer.tsx'

const CLASE_INPUT =
  'mt-1 w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:opacity-70'

interface ProductoLinea {
  id: string
  sku: string
  nombre: string
  unidadMedidaId: string
  unidadMedida: string
  unidadMedidaNombre: string
  decimales: number
  cantidadMinima: number
  incremento: number
}

interface LineaAgregada {
  key: number
  producto: ProductoLinea
  cantidad: string
}

const CLASE_OPCION_PEDIDO =
  'rounded-md border border-slate-300 bg-white px-3 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50'

function aInputFecha(iso: string | null): string {
  if (!iso) return ''
  return iso.slice(0, 10)
}

function formatearEscala(escalado: number, decimales: number): string {
  if (decimales <= 0) return String(escalado)
  const factor = 10 ** decimales
  const signo = escalado < 0 ? '-' : ''
  const absoluto = Math.abs(escalado)
  const entero = Math.floor(absoluto / factor)
  const resto = absoluto % factor
  const fraccion = String(resto).padStart(decimales, '0').replace(/0+$/, '')
  return fraccion ? `${signo}${entero}.${fraccion}` : `${signo}${entero}`
}

function formatearCantidad(valor: number, decimales: number): string {
  return formatearEscala(Math.round(valor * 10 ** decimales), decimales)
}

function parsearCantidad(texto: string): number | null {
  const normalizado = texto.trim().replace(',', '.')
  if (!normalizado || !/^\d+(?:\.\d+)?$/.test(normalizado)) return null
  const valor = Number(normalizado)
  return Number.isFinite(valor) ? valor : null
}

function validarCantidad(texto: string, producto: ProductoLinea): string | null {
  const normalizado = texto.trim().replace(',', '.')
  if (!normalizado) return 'Ingresa una cantidad.'
  if (!/^\d+(?:\.\d+)?$/.test(normalizado)) {
    return 'La cantidad debe ser un número mayor que cero.'
  }
  const decimalesTexto = (normalizado.split('.')[1] ?? '').replace(/0+$/, '').length
  if (decimalesTexto > producto.decimales) {
    return producto.decimales === 0
      ? `La unidad ${producto.unidadMedida} no admite decimales.`
      : `La unidad ${producto.unidadMedida} admite como máximo ${producto.decimales} decimal${producto.decimales === 1 ? '' : 'es'}.`
  }
  const valor = Number(normalizado)
  if (!Number.isFinite(valor) || valor <= 0) {
    return 'La cantidad debe ser mayor que cero.'
  }
  const escala = 10 ** producto.decimales
  const valorEsc = Math.round(valor * escala)
  const minEsc = Math.round(producto.cantidadMinima * escala)
  const incEsc = Math.round(producto.incremento * escala)
  if (valorEsc < minEsc) {
    return `La cantidad mínima en ${producto.unidadMedida} es ${formatearCantidad(producto.cantidadMinima, producto.decimales)}.`
  }
  if (incEsc <= 0 || (valorEsc - minEsc) % incEsc !== 0) {
    const incremento = formatearCantidad(producto.incremento, producto.decimales)
    const minimo = formatearCantidad(producto.cantidadMinima, producto.decimales)
    return `La cantidad debe avanzar de ${incremento} en ${incremento} a partir de ${minimo}.`
  }
  return null
}

function convertirProducto(producto: Producto): ProductoLinea {
  return {
    id: producto.id,
    sku: producto.sku,
    nombre: producto.nombre,
    unidadMedidaId: producto.unidadMedidaId,
    unidadMedida: producto.unidadMedida,
    unidadMedidaNombre: producto.unidadMedidaNombre,
    decimales: producto.decimales,
    cantidadMinima: producto.cantidadMinima,
    incremento: producto.incremento,
  }
}

/**
 * Formulario único de alta/edición de pedido (spec-004, enmienda
 * 2026-12-22): datos generales con fechas sin hora, selects autocompletados
 * (ADR-0008) y editor de líneas con producto + cantidad + «Agregar»; cada
 * línea agregada muestra la unidad visible, botones − / + por incremento
 * respetando el mínimo y «Quitar». El alta rápida de cliente se hace en
 * drawer sin perder lo tecleado (CA-03).
 */
export function PedidoForm({
  pedido,
  onGuardado,
}: {
  pedido?: Pedido
  onGuardado: (pedido: Pedido) => void
}) {
  const queryClient = useQueryClient()
  const siguienteKey = useRef((pedido?.lineas.length ?? 0) + 1)

  const [clienteId, setClienteId] = useState(pedido?.clienteId ?? '')
  const [almacenId, setAlmacenId] = useState(pedido?.almacenId ?? '')
  const [direccionEntrega, setDireccionEntrega] = useState(pedido?.direccionEntrega ?? '')
  const [ventanaInicio, setVentanaInicio] = useState(
    aInputFecha(pedido?.ventanaEntregaInicio ?? null),
  )
  const [ventanaFin, setVentanaFin] = useState(aInputFecha(pedido?.ventanaEntregaFin ?? null))
  const [notas, setNotas] = useState(pedido?.notas ?? '')
  const [lineas, setLineas] = useState<LineaAgregada[]>(() => {
    if (!pedido) return []
    return pedido.lineas.map((l, i) => ({
      key: i + 1,
      producto: {
        id: l.productoId,
        sku: l.productoSku,
        nombre: l.productoNombre,
        unidadMedidaId: l.unidadMedidaId,
        unidadMedida: l.unidadMedida,
        unidadMedidaNombre: l.unidadMedidaNombre,
        decimales: l.decimales,
        cantidadMinima: l.cantidadMinima,
        incremento: l.incremento,
      },
      cantidad: formatearCantidad(l.cantidad, l.decimales),
    }))
  })
  const [productoEntrada, setProductoEntrada] = useState<ProductoLinea | null>(null)
  const [cantidadEntrada, setCantidadEntrada] = useState('')
  const [errorEntrada, setErrorEntrada] = useState<string | null>(null)
  const [errores, setErrores] = useState<Record<string, string>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [clienteDrawerAbierto, setClienteDrawerAbierto] = useState(false)

  const estructuraQuery = useQuery({
    queryKey: ['estructura'],
    queryFn: obtenerEstructura,
  })
  const clientesQuery = useQuery({
    queryKey: ['clientes', 'selector'],
    queryFn: () => listarClientes('', 1, 100),
  })

  const almacenesActivos = (estructuraQuery.data?.almacenes ?? []).filter((a) => a.activo)
  const clientes = clientesQuery.data?.items ?? []

  const opcionesClientes = clientes.map((c) => ({
    value: c.id,
    label: c.nombre,
    description: c.tipo,
  }))
  const opcionesAlmacenes = almacenesActivos.map((a) => ({
    value: a.id,
    label: `${a.codigo} · ${a.nombre}`,
  }))

  const guardarMutation = useMutation({
    mutationFn: (datos: DatosPedido) =>
      pedido ? editarPedido(pedido.id, datos) : crearPedido(datos),
    onSuccess: async (guardado) => {
      await queryClient.invalidateQueries({ queryKey: ['pedidos'] })
      await Swal.fire({
        icon: 'success',
        title: pedido ? 'Pedido actualizado' : 'Pedido registrado',
        timer: 1600,
        showConfirmButton: false,
      })
      onGuardado(guardado)
    },
    onError: (err) => {
      setFormError(
        err instanceof ApiError ? err.message : 'No se pudo guardar el pedido.',
      )
    },
  })

  const limpiarEntrada = () => {
    setProductoEntrada(null)
    setCantidadEntrada('')
    setErrorEntrada(null)
  }

  const seleccionarProducto = (producto: Producto) => {
    const linea = convertirProducto(producto)
    setProductoEntrada(linea)
    setCantidadEntrada(formatearCantidad(linea.cantidadMinima, linea.decimales))
    setErrorEntrada(null)
  }

  const agregarLinea = () => {
    if (!productoEntrada) {
      setErrorEntrada('Elige un producto para la línea.')
      return
    }
    const error = validarCantidad(cantidadEntrada, productoEntrada)
    if (error) {
      setErrorEntrada(error)
      return
    }
    if (lineas.some((l) => l.producto.id === productoEntrada.id)) {
      setErrorEntrada('Ese producto ya está agregado en el pedido.')
      return
    }
    const valor = parsearCantidad(cantidadEntrada)!
    const key = siguienteKey.current++
    setLineas((prev) => [
      ...prev,
      {
        key,
        producto: productoEntrada,
        cantidad: formatearCantidad(valor, productoEntrada.decimales),
      },
    ])
    limpiarEntrada()
    setErrores((prev) => {
      const copia = { ...prev }
      delete copia['lineas']
      delete copia[`linea-${key}`]
      return copia
    })
  }

  const quitarLinea = (key: number) => {
    setLineas((prev) => prev.filter((l) => l.key !== key))
    setErrores((prev) => {
      const copia = { ...prev }
      delete copia[`linea-${key}`]
      delete copia['lineas']
      return copia
    })
  }

  const cambiarCantidad = (key: number, valor: string) => {
    setLineas((prev) => prev.map((l) => (l.key === key ? { ...l, cantidad: valor } : l)))
    setErrores((prev) => {
      if (!prev[`linea-${key}`]) return prev
      const copia = { ...prev }
      delete copia[`linea-${key}`]
      return copia
    })
  }

  const ajustarCantidad = (key: number, delta: number) => {
    setLineas((prev) =>
      prev.map((l) => {
        if (l.key !== key) return l
        const escala = 10 ** l.producto.decimales
        const minEsc = Math.round(l.producto.cantidadMinima * escala)
        const incEsc = Math.max(1, Math.round(l.producto.incremento * escala))
        const actual = parsearCantidad(l.cantidad)
        const actualEsc = actual === null ? minEsc : Math.round(actual * escala)
        let nuevoEsc = actualEsc + delta * incEsc
        if (nuevoEsc < minEsc) nuevoEsc = minEsc
        return { ...l, cantidad: formatearEscala(nuevoEsc, l.producto.decimales) }
      }),
    )
    setErrores((prev) => {
      if (!prev[`linea-${key}`]) return prev
      const copia = { ...prev }
      delete copia[`linea-${key}`]
      return copia
    })
  }

  const puedeRestar = (linea: LineaAgregada): boolean => {
    const actual = parsearCantidad(linea.cantidad)
    if (actual === null) return true
    const escala = 10 ** linea.producto.decimales
    return (
      Math.round(actual * escala) > Math.round(linea.producto.cantidadMinima * escala)
    )
  }

  const handleCantidadEntradaKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === 'Enter') {
      e.preventDefault()
      agregarLinea()
    }
  }

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    const nuevosErrores: Record<string, string> = {}

    if (!clienteId) nuevosErrores.cliente = 'Selecciona un cliente.'
    if (!almacenId) nuevosErrores.almacen = 'Selecciona un almacén de origen.'
    if (!direccionEntrega.trim()) {
      nuevosErrores.direccion = 'Falta la dirección de entrega.'
    } else if (direccionEntrega.trim().length > 300) {
      nuevosErrores.direccion = 'La dirección de entrega supera 300 caracteres.'
    }
    if (notas.trim().length > 1000) {
      nuevosErrores.notas = 'Las notas superan 1000 caracteres.'
    }
    if (ventanaInicio && ventanaFin && ventanaFin < ventanaInicio) {
      nuevosErrores.ventana = 'El fin de la ventana no puede ser anterior a su inicio.'
    }

    const lineasValidas: { productoId: string; cantidad: number }[] = []
    for (const linea of lineas) {
      const error = validarCantidad(linea.cantidad, linea.producto)
      if (error) {
        nuevosErrores[`linea-${linea.key}`] = error
        continue
      }
      lineasValidas.push({
        productoId: linea.producto.id,
        cantidad: parsearCantidad(linea.cantidad)!,
      })
    }

    if (productoEntrada) {
      setErrorEntrada(
        'Pulsa «Agregar» para incluir este producto en el pedido o cancela la selección antes de guardar.',
      )
    } else {
      setErrorEntrada(null)
    }

    if (lineas.length === 0 && !productoEntrada) {
      nuevosErrores.lineas = 'Agrega al menos una línea con producto y cantidad.'
    }

    if (Object.keys(nuevosErrores).length > 0 || productoEntrada) {
      setErrores(nuevosErrores)
      return
    }
    setErrores({})

    const datos: DatosPedido = {
      clienteId,
      almacenId,
      direccionEntrega: direccionEntrega.trim(),
      ventanaEntregaInicio: ventanaInicio || null,
      ventanaEntregaFin: ventanaFin || null,
      notas: notas.trim() || null,
      lineas: lineasValidas,
    }
    guardarMutation.mutate(datos)
  }

  const excluirIds = lineas.map((l) => l.producto.id)
  const errorCliente = errores.cliente
  const errorAlmacen = errores.almacen

  return (
    <section className="mx-auto max-w-5xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">
            {pedido ? `Editar pedido ${pedido.numero}` : 'Nuevo pedido'}
          </h1>
          <p className="mt-1 text-sm text-slate-500">
            Carga manual del pedido con su almacén de origen y líneas de productos.
          </p>
        </div>
        <Link
          to={pedido ? `/pedidos/${pedido.id}` : '/pedidos'}
          className={CLASE_OPCION_PEDIDO}
        >
          Volver
        </Link>
      </div>

      {formError && (
        <p
          role="alert"
          className="mt-4 rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700"
        >
          {formError}
        </p>
      )}

      <form onSubmit={handleSubmit} className="mt-5 space-y-6" noValidate>
        <div className="rounded-lg border border-slate-200 bg-white p-5">
          <h2 className="text-base font-semibold text-slate-900">Datos generales</h2>
          <div className="mt-4 grid gap-4 md:grid-cols-2">
            <div>
              <div className="flex items-start gap-2">
                <div className="flex-1">
                  <SelectAutocomplete
                    label="Cliente"
                    placeholder="Buscar cliente por nombre…"
                    options={opcionesClientes}
                    value={clienteId}
                    onChange={setClienteId}
                    loading={clientesQuery.isLoading}
                    emptyText="No hay clientes registrados"
                    error={errorCliente}
                  />
                </div>
                <button
                  type="button"
                  onClick={() => setClienteDrawerAbierto(true)}
                  className="mt-6 shrink-0 rounded-md border border-indigo-300 px-3 py-2 text-sm font-medium text-indigo-700 hover:bg-indigo-50"
                >
                  Nuevo cliente
                </button>
              </div>
            </div>

            <div>
              <SelectAutocomplete
                label="Almacén de origen"
                placeholder="Buscar almacén…"
                options={opcionesAlmacenes}
                value={almacenId}
                onChange={setAlmacenId}
                loading={estructuraQuery.isLoading}
                emptyText="No hay almacenes activos"
                error={errorAlmacen}
              />
              {almacenesActivos.length === 0 && !estructuraQuery.isLoading && (
                <p className="mt-1 text-xs text-amber-700">
                  No hay almacenes activos. Crea o reactiva uno en «Almacenes».
                </p>
              )}
            </div>

            <div className="md:col-span-2">
              <label
                htmlFor="pedido-direccion"
                className="block text-sm font-medium text-slate-700"
              >
                Dirección de entrega
              </label>
              <input
                id="pedido-direccion"
                required
                maxLength={300}
                value={direccionEntrega}
                onChange={(e) => setDireccionEntrega(e.target.value)}
                className={CLASE_INPUT}
                placeholder="Calle, número, distrito, referencia…"
              />
              {errores.direccion && (
                <p role="alert" className="mt-1 text-xs text-red-700">
                  {errores.direccion}
                </p>
              )}
            </div>

            <div>
              <label
                htmlFor="pedido-ventana-inicio"
                className="block text-sm font-medium text-slate-700"
              >
                Ventana de entrega: desde
              </label>
              <input
                id="pedido-ventana-inicio"
                type="date"
                value={ventanaInicio}
                onChange={(e) => setVentanaInicio(e.target.value)}
                className={CLASE_INPUT}
              />
            </div>
            <div>
              <label
                htmlFor="pedido-ventana-fin"
                className="block text-sm font-medium text-slate-700"
              >
                Ventana de entrega: hasta
              </label>
              <input
                id="pedido-ventana-fin"
                type="date"
                value={ventanaFin}
                onChange={(e) => setVentanaFin(e.target.value)}
                className={CLASE_INPUT}
              />
            </div>
            <p className="text-xs text-slate-400 md:col-span-2">
              Solo fechas, sin hora. Ambas son opcionales; si las indicas, la fecha
              «hasta» no puede ser anterior a «desde».
            </p>
            {errores.ventana && (
              <p role="alert" className="text-xs text-red-700 md:col-span-2">
                {errores.ventana}
              </p>
            )}

            <div className="md:col-span-2">
              <label htmlFor="pedido-notas" className="block text-sm font-medium text-slate-700">
                Notas
              </label>
              <textarea
                id="pedido-notas"
                rows={2}
                maxLength={1000}
                value={notas}
                onChange={(e) => setNotas(e.target.value)}
                className={CLASE_INPUT}
                placeholder="Opcional"
              />
              {errores.notas && (
                <p role="alert" className="mt-1 text-xs text-red-700">
                  {errores.notas}
                </p>
              )}
            </div>
          </div>
        </div>

        <div className="rounded-lg border border-slate-200 bg-white p-5">
          <div>
            <h2 className="text-base font-semibold text-slate-900">Líneas del pedido</h2>
            <p className="mt-0.5 text-xs text-slate-500">
              Elige un producto, indica la cantidad y pulsa «Agregar». Un producto
              agregado desaparece del selector para evitar duplicados; la cantidad
              respeta la unidad configurada por la empresa.
            </p>
          </div>

          <div className="mt-4 rounded-lg border border-indigo-200 bg-indigo-50/40 p-4">
            <div className="grid items-start gap-3 md:grid-cols-[1fr_11rem_auto]">
              <div>
                {productoEntrada ? (
                  <div>
                    <span className="block text-sm font-medium text-slate-700">Producto</span>
                    <div className="mt-1 rounded-md border border-slate-200 bg-white px-3 py-2">
                      <p className="text-sm font-medium text-slate-900">
                        {productoEntrada.nombre}
                      </p>
                      <p className="text-xs text-slate-500">
                        {productoEntrada.sku} · {productoEntrada.unidadMedida} ·{' '}
                        {productoEntrada.unidadMedidaNombre}
                      </p>
                    </div>
                    <button
                      type="button"
                      onClick={limpiarEntrada}
                      className="mt-1 text-xs font-medium text-indigo-700 hover:underline"
                    >
                      Cambiar producto
                    </button>
                  </div>
                ) : (
                  <BuscadorProducto
                    label="Producto"
                    excluirIds={excluirIds}
                    onSeleccionar={seleccionarProducto}
                  />
                )}
              </div>

              <div>
                <label
                  htmlFor="pedido-linea-entrada-cantidad"
                  className="block text-sm font-medium text-slate-700"
                >
                  Cantidad
                </label>
                <div className="relative">
                  <input
                    id="pedido-linea-entrada-cantidad"
                    type="text"
                    inputMode="decimal"
                    autoComplete="off"
                    disabled={!productoEntrada}
                    value={cantidadEntrada}
                    onChange={(e) => {
                      setCantidadEntrada(e.target.value)
                      setErrorEntrada(null)
                    }}
                    onKeyDown={handleCantidadEntradaKeyDown}
                    className={`${CLASE_INPUT} pr-14`}
                    placeholder={productoEntrada ? '0' : 'Elige un producto'}
                  />
                  {productoEntrada && (
                    <span className="pointer-events-none absolute inset-y-0 right-3 top-1 flex items-center pt-1 text-xs font-medium text-slate-400">
                      {productoEntrada.unidadMedida}
                    </span>
                  )}
                </div>
              </div>

              <button
                type="button"
                onClick={agregarLinea}
                disabled={!productoEntrada || guardarMutation.isPending}
                className="mt-6 rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-50 md:mt-6"
              >
                Agregar
              </button>
            </div>

            {productoEntrada && (
              <p className="mt-2 text-xs text-slate-500">
                Unidad {productoEntrada.unidadMedida} ({productoEntrada.unidadMedidaNombre}) ·
                mínimo {formatearCantidad(productoEntrada.cantidadMinima, productoEntrada.decimales)} ·
                incremento {formatearCantidad(productoEntrada.incremento, productoEntrada.decimales)} ·
                {productoEntrada.decimales === 0
                  ? ' sin decimales'
                  : ` hasta ${productoEntrada.decimales} decimal${productoEntrada.decimales === 1 ? '' : 'es'}`}
              </p>
            )}

            {errorEntrada && (
              <p role="alert" className="mt-2 text-xs font-medium text-red-700">
                {errorEntrada}
              </p>
            )}
          </div>

          {errores.lineas && (
            <p role="alert" className="mt-3 text-sm text-red-700">
              {errores.lineas}
            </p>
          )}

          <div className="mt-4 space-y-2">
            {lineas.map((linea) => {
              const error = errores[`linea-${linea.key}`]
              const idCantidad = `pedido-linea-cantidad-${linea.key}`
              const { producto } = linea
              const minimo = formatearCantidad(producto.cantidadMinima, producto.decimales)
              const incremento = formatearCantidad(producto.incremento, producto.decimales)
              return (
                <div
                  key={linea.key}
                  className="rounded-md border border-slate-200 bg-white p-3 shadow-sm"
                >
                  <div className="grid items-center gap-3 md:grid-cols-[1fr_auto_auto]">
                    <div>
                      <p className="text-sm font-medium text-slate-900">
                        {producto.nombre}
                      </p>
                      <p className="mt-0.5 flex flex-wrap items-center gap-1.5 text-xs text-slate-500">
                        <span>{producto.sku}</span>
                        <span className="rounded-full bg-slate-100 px-2 py-0.5 font-medium text-slate-700">
                          {producto.unidadMedida} · {producto.unidadMedidaNombre}
                        </span>
                        <span>
                          mín. {minimo} · inc. {incremento}
                        </span>
                      </p>
                    </div>

                    <div className="flex items-center gap-1">
                      <button
                        type="button"
                        aria-label={`Restar ${incremento} ${producto.unidadMedida} a ${producto.nombre}`}
                        title={`Restar ${incremento} ${producto.unidadMedida}`}
                        disabled={!puedeRestar(linea)}
                        onClick={() => ajustarCantidad(linea.key, -1)}
                        className="h-9 w-9 rounded-md border border-slate-300 text-base font-semibold text-slate-700 hover:bg-slate-50 disabled:cursor-not-allowed disabled:opacity-40"
                      >
                        −
                      </button>
                      <label htmlFor={idCantidad} className="sr-only">
                        Cantidad de {producto.nombre} ({producto.unidadMedida})
                      </label>
                      <input
                        id={idCantidad}
                        type="text"
                        inputMode="decimal"
                        autoComplete="off"
                        value={linea.cantidad}
                        onChange={(e) => cambiarCantidad(linea.key, e.target.value)}
                        className="h-9 w-24 rounded-md border border-slate-300 px-2 text-center text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500"
                      />
                      <button
                        type="button"
                        aria-label={`Sumar ${incremento} ${producto.unidadMedida} a ${producto.nombre}`}
                        title={`Sumar ${incremento} ${producto.unidadMedida}`}
                        onClick={() => ajustarCantidad(linea.key, 1)}
                        className="h-9 w-9 rounded-md border border-slate-300 text-base font-semibold text-slate-700 hover:bg-slate-50"
                      >
                        +
                      </button>
                      <span className="ml-1 text-xs font-medium text-slate-500">
                        {producto.unidadMedida}
                      </span>
                    </div>

                    <button
                      type="button"
                      onClick={() => quitarLinea(linea.key)}
                      className="justify-self-start rounded-md border border-red-300 px-3 py-2 text-sm font-medium text-red-700 hover:bg-red-50"
                    >
                      Quitar
                    </button>
                  </div>
                  {error && (
                    <p role="alert" className="mt-2 text-xs text-red-700">
                      {error}
                    </p>
                  )}
                </div>
              )
            })}

            {lineas.length === 0 && (
              <p className="rounded-md border border-dashed border-slate-300 px-3 py-6 text-center text-sm text-slate-500">
                Aún no hay líneas agregadas. Elige un producto arriba, indica la
                cantidad y pulsa «Agregar».
              </p>
            )}
          </div>
        </div>

        <div className="flex flex-wrap justify-end gap-2">
          <Link
            to={pedido ? `/pedidos/${pedido.id}` : '/pedidos'}
            className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Cancelar
          </Link>
          <button
            type="submit"
            disabled={guardarMutation.isPending}
            className="rounded-md bg-indigo-600 px-5 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
          >
            {guardarMutation.isPending
              ? 'Guardando…'
              : pedido
                ? 'Guardar cambios'
                : 'Registrar pedido'}
          </button>
        </div>
      </form>

      <ClienteDrawer
        open={clienteDrawerAbierto}
        onClose={() => setClienteDrawerAbierto(false)}
        onGuardado={(cliente) => {
          void queryClient.invalidateQueries({ queryKey: ['clientes'] })
          setClienteId(cliente.id)
        }}
      />
    </section>
  )
}
