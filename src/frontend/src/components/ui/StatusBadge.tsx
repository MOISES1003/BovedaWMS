const ESTADO_CLASSES: Record<string, string> = {
  Registrado: 'bg-slate-100 text-slate-700',
  Validado: 'bg-blue-100 text-blue-700',
  'En preparación': 'bg-amber-100 text-amber-800',
  Preparado: 'bg-teal-100 text-teal-700',
  'Asignado a transportista': 'bg-violet-100 text-violet-700',
  Recogido: 'bg-indigo-100 text-indigo-700',
  'En ruta': 'bg-indigo-100 text-indigo-700',
  Entregado: 'bg-green-100 text-green-700',
  Cancelado: 'bg-red-100 text-red-700',
  Devuelto: 'bg-orange-100 text-orange-700',
  Incidencia: 'bg-orange-100 text-orange-700',
}

/** Chip de color por estado del pedido (diseno-interfaz.md). */
export function StatusBadge({ estado }: { estado: string }) {
  const classes = ESTADO_CLASSES[estado] ?? 'bg-slate-100 text-slate-700'
  return (
    <span
      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${classes}`}
    >
      {estado}
    </span>
  )
}
