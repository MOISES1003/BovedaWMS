import { useEffect, useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import Swal from 'sweetalert2'

import { Drawer } from '../../../components/ui/Drawer.tsx'
import { SelectAutocomplete } from '../../../components/ui/SelectAutocomplete.tsx'
import { ApiError } from '../../../lib/api.ts'
import { crearCliente, editarCliente, type Cliente } from '../api.ts'

const CLASE_INPUT =
  'mt-1 w-full rounded-md border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none focus:ring-1 focus:ring-indigo-500'

/**
 * Alta rápida y edición de cliente en drawer lateral (spec-004). Lo usan la
 * pantalla de clientes y el alta de pedido (CA-03) sin perder lo tecleado.
 */
export function ClienteDrawer({
  open,
  cliente,
  onClose,
  onGuardado,
}: {
  open: boolean
  cliente?: Cliente | null
  onClose: () => void
  onGuardado?: (cliente: Cliente) => void
}) {
  const queryClient = useQueryClient()
  const [tipo, setTipo] = useState(cliente?.tipo ?? 'persona')
  const [nombre, setNombre] = useState(cliente?.nombre ?? '')
  const [email, setEmail] = useState(cliente?.email ?? '')
  const [telefono, setTelefono] = useState(cliente?.telefono ?? '')
  const [direccion, setDireccion] = useState(cliente?.direccion ?? '')
  const [formError, setFormError] = useState<string | null>(null)
  const [errorNombre, setErrorNombre] = useState<string | null>(null)

  // Reinicia el formulario cada vez que se abre el drawer (nuevo o edición).
  useEffect(() => {
    if (!open) return
    setTipo(cliente?.tipo ?? 'persona')
    setNombre(cliente?.nombre ?? '')
    setEmail(cliente?.email ?? '')
    setTelefono(cliente?.telefono ?? '')
    setDireccion(cliente?.direccion ?? '')
    setFormError(null)
    setErrorNombre(null)
  }, [open, cliente])

  const guardarMutation = useMutation({
    mutationFn: () => {
      const datos = {
        tipo,
        nombre,
        email: email.trim() || null,
        telefono: telefono.trim() || null,
        direccion: direccion.trim() || null,
      }
      return cliente ? editarCliente(cliente.id, datos) : crearCliente(datos)
    },
    onSuccess: async (guardado) => {
      await queryClient.invalidateQueries({ queryKey: ['clientes'] })
      await Swal.fire({
        icon: 'success',
        title: cliente ? 'Cliente actualizado' : 'Cliente creado',
        timer: 1600,
        showConfirmButton: false,
      })
      onGuardado?.(guardado)
      onClose()
    },
    onError: (err) => {
      const mensaje =
        err instanceof ApiError ? err.message : 'No se pudo guardar el cliente.'
      if (mensaje.toLowerCase().includes('nombre')) setErrorNombre(mensaje)
      else setFormError(mensaje)
    },
  })

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault()
    setFormError(null)
    setErrorNombre(null)
    if (!nombre.trim()) {
      setErrorNombre('Falta el nombre del cliente.')
      return
    }
    guardarMutation.mutate()
  }

  return (
    <Drawer
      open={open}
      title={cliente ? 'Editar cliente' : 'Nuevo cliente'}
      onClose={onClose}
    >
      <form onSubmit={handleSubmit} className="space-y-4" noValidate>
        {formError && (
          <p
            role="alert"
            className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700"
          >
            {formError}
          </p>
        )}
        <div>
          <SelectAutocomplete
            label="Tipo de cliente"
            options={[
              { value: 'persona', label: 'Persona' },
              { value: 'empresa', label: 'Empresa' },
            ]}
            value={tipo}
            onChange={setTipo}
          />
        </div>
        <div>
          <label htmlFor="cliente-nombre" className="block text-sm font-medium text-slate-700">
            Nombre
          </label>
          <input
            id="cliente-nombre"
            required
            maxLength={200}
            value={nombre}
            aria-invalid={errorNombre ? true : undefined}
            aria-describedby={errorNombre ? 'cliente-nombre-error' : undefined}
            onChange={(e) => setNombre(e.target.value)}
            className={CLASE_INPUT}
            placeholder="Nombre o razón social"
          />
          {errorNombre && (
            <p id="cliente-nombre-error" role="alert" className="mt-1 text-xs text-red-700">
              {errorNombre}
            </p>
          )}
        </div>
        <div>
          <label htmlFor="cliente-email" className="block text-sm font-medium text-slate-700">
            Email
          </label>
          <input
            id="cliente-email"
            type="email"
            maxLength={200}
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            className={CLASE_INPUT}
            placeholder="Opcional"
          />
        </div>
        <div>
          <label htmlFor="cliente-telefono" className="block text-sm font-medium text-slate-700">
            Teléfono
          </label>
          <input
            id="cliente-telefono"
            maxLength={30}
            value={telefono}
            onChange={(e) => setTelefono(e.target.value)}
            className={CLASE_INPUT}
            placeholder="Opcional"
          />
        </div>
        <div>
          <label htmlFor="cliente-direccion" className="block text-sm font-medium text-slate-700">
            Dirección
          </label>
          <textarea
            id="cliente-direccion"
            rows={2}
            maxLength={300}
            value={direccion}
            onChange={(e) => setDireccion(e.target.value)}
            className={CLASE_INPUT}
            placeholder="Opcional; la dirección de entrega se indica en cada pedido"
          />
        </div>
        <div className="flex justify-end gap-2 pt-2">
          <button
            type="button"
            onClick={onClose}
            className="rounded-md border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Cancelar
          </button>
          <button
            type="submit"
            disabled={guardarMutation.isPending}
            className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-60"
          >
            {guardarMutation.isPending
              ? 'Guardando…'
              : cliente
                ? 'Guardar cambios'
                : 'Crear cliente'}
          </button>
        </div>
      </form>
    </Drawer>
  )
}
