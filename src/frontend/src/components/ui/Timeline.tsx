export interface TimelineItem {
  etiqueta: string
  detalle?: string
  fecha?: string
}

/** Línea de tiempo de trazabilidad (compartida interno/cliente). */
export function Timeline({ items }: { items: readonly TimelineItem[] }) {
  if (items.length === 0) {
    return <p className="text-sm text-slate-500">Sin eventos todavía.</p>
  }

  return (
    <ol className="relative border-l border-slate-200 pl-5">
      {items.map((item, i) => (
        <li key={i} className="relative pb-4 last:pb-0">
          <span className="absolute -left-[27px] top-1 h-2.5 w-2.5 rounded-full bg-indigo-500" />
          <p className="text-sm font-medium text-slate-900">{item.etiqueta}</p>
          {item.detalle && <p className="text-sm text-slate-600">{item.detalle}</p>}
          {item.fecha && <p className="text-xs text-slate-400">{item.fecha}</p>}
        </li>
      ))}
    </ol>
  )
}
