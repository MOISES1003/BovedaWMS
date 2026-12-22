import { useNavigate } from 'react-router-dom'

import { PedidoForm } from '../components/PedidoForm.tsx'

/** Alta manual de pedido en pantalla única (spec-004, CA-01/CA-03). */
export function PedidoNuevoPage() {
  const navigate = useNavigate()
  return (
    <PedidoForm
      onGuardado={(pedido) => navigate(`/pedidos/${pedido.id}`, { replace: true })}
    />
  )
}
