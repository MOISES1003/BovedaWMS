import { useDeferredValue, useMemo, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useCombobox } from 'downshift'

import { buscarProductos, type Producto } from '../api.ts'

/**
 * Búsqueda rápida de productos activos para formularios (spec-003, enmienda
 * 2026-12-22). Reescrita sobre `useCombobox` de Downshift (ADR-0008):
 * accesible con teclado y clic, excluye los productos ya agregados
 * (`excluirIds`) y devuelve el producto elegido sin conservar el texto.
 */
export function BuscadorProducto({
  onSeleccionar,
  excluirIds = [],
  label = 'Producto',
  placeholder = 'Buscar por nombre, SKU o código de barras…',
  disabled = false,
  error,
}: {
  onSeleccionar: (producto: Producto) => void
  excluirIds?: string[]
  label?: string
  placeholder?: string
  disabled?: boolean
  error?: string
}) {
  const [termino, setTermino] = useState('')
  const consulta = useDeferredValue(termino.trim())

  const resultadosQuery = useQuery({
    queryKey: ['catalogo-buscar', consulta],
    queryFn: () => buscarProductos(consulta),
    enabled: consulta.length > 0,
  })

  const excluidos = useMemo(() => new Set(excluirIds), [excluirIds])
  const resultados = useMemo(
    () => (resultadosQuery.data ?? []).filter((p) => !excluidos.has(p.id)),
    [resultadosQuery.data, excluidos],
  )

  const {
    isOpen,
    getLabelProps,
    getMenuProps,
    getInputProps,
    getItemProps,
    highlightedIndex,
    closeMenu,
  } = useCombobox<Producto>({
    items: resultados,
    itemToString: (item) => (item ? `${item.nombre} (${item.sku})` : ''),
    inputValue: termino,
    selectedItem: null,
    onInputValueChange: ({ inputValue }) => {
      setTermino(inputValue ?? '')
    },
    onSelectedItemChange: ({ selectedItem }) => {
      if (!selectedItem) return
      setTermino('')
      closeMenu()
      onSeleccionar(selectedItem)
    },
    stateReducer: (_state, { type, changes }) => {
      if (
        type === useCombobox.stateChangeTypes.ItemClick ||
        type === useCombobox.stateChangeTypes.InputKeyDownEnter
      ) {
        return { ...changes, inputValue: '' }
      }
      return changes
    },
  })

  const mostrarLista = isOpen && consulta.length > 0

  return (
    <div className="relative">
      <label
        {...getLabelProps()}
        className="block text-sm font-medium text-slate-700"
      >
        {label}
      </label>
      <input
        {...getInputProps({
          disabled,
          placeholder,
          onKeyDown: (e) => {
            // Enter elige la opción resaltada; nunca debe enviar el formulario.
            if (e.key === 'Enter') e.preventDefault()
          },
          className:
            'mt-1 w-full rounded-md border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:opacity-70',
        })}
      />

      <ul
        {...getMenuProps({
          className: `absolute z-30 mt-1 max-h-64 w-full overflow-y-auto rounded-md border border-slate-200 bg-white shadow-lg ${
            mostrarLista ? '' : 'hidden'
          }`,
        })}
      >
        {mostrarLista && (
          <>
            {resultadosQuery.isLoading && (
              <li className="px-3 py-2 text-sm text-slate-500">Buscando…</li>
            )}
            {resultadosQuery.isError && (
              <li className="px-3 py-2 text-sm text-red-700">
                No se pudo buscar productos. Intenta de nuevo.
              </li>
            )}
            {resultadosQuery.isSuccess && resultados.length === 0 && (
              <li className="px-3 py-2 text-sm text-slate-500">
                Sin productos activos disponibles para ese criterio.
              </li>
            )}
            {!resultadosQuery.isLoading &&
              resultados.map((producto, index) => (
                <li
                  key={producto.id}
                  {...getItemProps({
                    item: producto,
                    index,
                    className: `flex cursor-pointer items-start justify-between gap-2 border-b border-slate-100 px-3 py-2 text-left last:border-0 ${
                      highlightedIndex === index
                        ? 'bg-indigo-50 text-indigo-900'
                        : 'hover:bg-indigo-50'
                    }`,
                  })}
                >
                  <span>
                    <span className="block text-sm font-medium text-slate-900">
                      {producto.nombre}
                    </span>
                    <span className="block text-xs text-slate-500">
                      {producto.sku} · {producto.unidadMedida}
                      {producto.codigoBarras ? ` · ${producto.codigoBarras}` : ''}
                    </span>
                  </span>
                  {producto.requiereLote && (
                    <span className="shrink-0 rounded-full bg-amber-100 px-2 py-0.5 text-[11px] font-medium text-amber-800">
                      Requiere lote
                    </span>
                  )}
                </li>
              ))}
          </>
        )}
      </ul>

      {error && (
        <p role="alert" className="mt-1 text-xs text-red-700">
          {error}
        </p>
      )}
    </div>
  )
}
