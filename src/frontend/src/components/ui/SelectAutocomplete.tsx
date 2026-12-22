import { useEffect, useId, useMemo, useState } from 'react'
import { useCombobox } from 'downshift'

export interface SelectOption {
  value: string
  label: string
  description?: string
}

interface SelectAutocompleteProps {
  id?: string
  label?: string
  hideLabel?: boolean
  placeholder?: string
  options: SelectOption[]
  value: string
  onChange: (value: string) => void
  allowClear?: boolean
  disabled?: boolean
  loading?: boolean
  emptyText?: string
  helpText?: string
  error?: string
  className?: string
  compact?: boolean
}

const CLASE_INPUT =
  'w-full rounded-md border border-slate-300 bg-white px-3 py-2 pr-16 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:opacity-70'
const CLASE_INPUT_COMPACTO =
  'w-full rounded-md border border-slate-300 bg-white px-2 py-1.5 pr-14 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:opacity-70'

/**
 * Select autocompletado reutilizable (ADR-0008): combobox accesible con
 * Downshift (`useCombobox`). Se escribe para filtrar, se elige con teclado o
 * clic y se limpia cuando `allowClear` está activo. Sustituye a todos los
 * `<select>` nativos de la aplicación.
 */
export function SelectAutocomplete({
  id,
  label,
  hideLabel = false,
  placeholder = 'Seleccionar…',
  options,
  value,
  onChange,
  allowClear = false,
  disabled = false,
  loading = false,
  emptyText = 'Sin opciones',
  helpText,
  error,
  className,
  compact = false,
}: SelectAutocompleteProps) {
  const autoId = useId()
  const inputId = id ?? `${autoId}-input`

  const selected = useMemo(
    () => options.find((o) => o.value === value) ?? null,
    [options, value],
  )
  const [inputValue, setInputValue] = useState(selected?.label ?? '')
  const [escribiendo, setEscribiendo] = useState(false)

  const items = useMemo(() => {
    if (!escribiendo) return options
    const term = inputValue.trim().toLowerCase()
    if (!term) return options
    return options.filter(
      (o) =>
        o.label.toLowerCase().includes(term) ||
        o.value.toLowerCase().includes(term) ||
        (o.description ?? '').toLowerCase().includes(term),
    )
  }, [options, inputValue, escribiendo])

  const {
    isOpen,
    getLabelProps,
    getMenuProps,
    getInputProps,
    getItemProps,
    getToggleButtonProps,
    highlightedIndex,
    closeMenu,
  } = useCombobox<SelectOption>({
    items,
    itemToString: (item) => item?.label ?? '',
    itemToKey: (item) => item?.value ?? '',
    inputValue,
    selectedItem: selected,
    onInputValueChange: ({ inputValue: nuevo, type }) => {
      if (type === useCombobox.stateChangeTypes.InputBlur) {
        setEscribiendo(false)
        setInputValue(selected?.label ?? '')
        return
      }
      if (type === useCombobox.stateChangeTypes.InputChange) {
        setEscribiendo(true)
      }
      setInputValue(nuevo ?? '')
    },
    onSelectedItemChange: ({ selectedItem }) => {
      setEscribiendo(false)
      setInputValue(selectedItem?.label ?? '')
      onChange(selectedItem?.value ?? '')
    },
    onIsOpenChange: ({ isOpen: abierto, selectedItem }) => {
      if (abierto) {
        setEscribiendo(false)
        setInputValue('')
        return
      }
      setEscribiendo(false)
      setInputValue((selectedItem ?? selected)?.label ?? '')
    },
  })

  // Mantiene el texto visible sincronizado cuando el valor cambia desde fuera.
  useEffect(() => {
    if (!isOpen && !escribiendo) {
      const etiqueta = selected?.label ?? ''
      setInputValue((prev) => (prev === etiqueta ? prev : etiqueta))
    }
  }, [selected, isOpen, escribiendo])

  const menuId = `${inputId}-menu`
  const labelId = `${inputId}-label`
  const tieneValor = value !== '' && selected !== null

  return (
    <div className={className ? `relative ${className}` : 'relative'}>
      {label && (
        <label
          {...getLabelProps({ id: labelId })}
          className={hideLabel ? 'sr-only' : 'block text-sm font-medium text-slate-700'}
        >
          {label}
        </label>
      )}
      <div className="relative">
        <input
          {...getInputProps({
            id: inputId,
            disabled,
            placeholder: selected ? undefined : placeholder,
            'aria-invalid': error ? true : undefined,
            className: compact ? CLASE_INPUT_COMPACTO : CLASE_INPUT,
          })}
        />
        {tieneValor && allowClear && !disabled && (
          <button
            type="button"
            aria-label="Limpiar selección"
            onClick={() => {
              closeMenu()
              setEscribiendo(false)
              setInputValue('')
              onChange('')
            }}
            className="absolute inset-y-0 right-8 flex items-center px-1 text-slate-400 hover:text-slate-700"
          >
            ✕
          </button>
        )}
        <button
          {...getToggleButtonProps({
            'aria-label': 'Mostrar opciones',
            disabled,
            tabIndex: -1,
            className:
              'absolute inset-y-0 right-0 flex items-center px-2.5 text-slate-400 hover:text-slate-700 disabled:opacity-50',
          })}
        >
          ▾
        </button>
      </div>

      <ul
        {...getMenuProps({
          id: menuId,
          className:
            'absolute z-30 mt-1 max-h-64 w-full overflow-y-auto rounded-md border border-slate-200 bg-white shadow-lg',
        })}
      >
        {isOpen && (
          <>
            {loading && (
              <li className="px-3 py-2 text-sm text-slate-500">Cargando…</li>
            )}
            {!loading && items.length === 0 && (
              <li className="px-3 py-2 text-sm text-slate-500">{emptyText}</li>
            )}
            {!loading &&
              items.map((item, index) => (
                <li
                  key={item.value}
                  {...getItemProps({
                    item,
                    index,
                    className: `flex cursor-pointer flex-col px-3 py-2 text-left text-sm ${
                      highlightedIndex === index
                        ? 'bg-indigo-50 text-indigo-900'
                        : 'text-slate-800'
                    } ${item.value === value ? 'font-medium' : ''}`,
                  })}
                >
                  <span>{item.label}</span>
                  {item.description && (
                    <span className="text-xs font-normal text-slate-500">
                      {item.description}
                    </span>
                  )}
                </li>
              ))}
          </>
        )}
      </ul>

      {helpText && !error && (
        <p className="mt-1 text-xs text-slate-400">{helpText}</p>
      )}
      {error && (
        <p role="alert" className="mt-1 text-xs text-red-700">
          {error}
        </p>
      )}
    </div>
  )
}
