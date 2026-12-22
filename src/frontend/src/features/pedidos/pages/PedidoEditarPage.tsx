import { useQuery } from '@tanstack/react-query'
import { useNavigate, useParams } from 'react-router-dom'

import { ApiError } from '../../../lib/api.ts'
import { obtenerPedido } from '../api.ts'
import { PedidoForm } from '../components/PedidoForm.tsx'

/** Edición completa solo mientras el pedido está «Registrado» (spec-004, CA-05). */
export function PedidoEditarPage() {
  const { id } = useParams<{ id: string }>()
  const navigate = useNavigate()

  const pedidoQuery = useQuery({
    queryKey: ['pedido', id],
    queryFn: () => obtenerPedido(id!),
    enabled: Boolean(id),
  })

  if (pedidoQuery.isLoading) {
    return <p className="text-sm text-slate-500">Cargando pedido…</p>
  }
  if (pedidoQuery.isError || !pedidoQuery.data) {
    return (
      <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
        {pedidoQuery.error instanceof ApiError
          ? pedidoQuery.error.message
          : 'No se pudo cargar el pedido.'}
      </p>
    )
  }

  const pedido = pedidoQuery.data
  if (pedido.estado !== 'Registrado') {
    return (
      <section className="mx-auto max-w-3xl">
        <p className="rounded-md border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          El pedido {pedido.numero} está en «{pedido.estado}» y ya no se puede editar.
          Solo se edita mientras está «Registrado».
        </p>
      </section>
    )
  }

  return (
    <PedidoForm
      pedido={pedido}
      onGuardado={(actualizado) =>
        navigate(`/pedidos/${actualizado.id}`, { replace: true })
      }
    />
  )
}
