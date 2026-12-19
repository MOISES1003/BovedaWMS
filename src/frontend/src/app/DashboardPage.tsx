import { useState } from 'react'

import { Drawer } from '../components/ui/Drawer.tsx'
import { StatusBadge } from '../components/ui/StatusBadge.tsx'
import { Timeline } from '../components/ui/Timeline.tsx'

const MODULOS = [
  { nombre: 'Identidad', spec: 'spec-001', fase: 'Fase 1' },
  { nombre: 'Almacén', spec: 'spec-002', fase: 'Fase 1' },
  { nombre: 'Catálogo', spec: 'spec-003', fase: 'Fase 1' },
  { nombre: 'Pedidos', spec: 'spec-004', fase: 'Fase 1' },
  { nombre: 'Trazabilidad', spec: 'spec-005', fase: 'Fase 1' },
  { nombre: 'Inventario', spec: 'spec-006', fase: 'Fase 1' },
  { nombre: 'Transporte', spec: 'spec-007', fase: 'Fase 2' },
  { nombre: 'Portal cliente', spec: 'spec-008', fase: 'Fase 2' },
]

/** Panel base: muestra el estado de la arquitectura, sin datos de negocio. */
export function DashboardPage() {
  const [drawerOpen, setDrawerOpen] = useState(false)

  return (
    <section className="mx-auto max-w-5xl">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <h1 className="text-2xl font-semibold text-slate-900">Panel</h1>
          <p className="mt-1 text-sm text-slate-500">
            Arquitectura base creada. Las funcionalidades llegan por spec, en
            orden (spec-001 → spec-008).
          </p>
        </div>
        <button
          type="button"
          onClick={() => setDrawerOpen(true)}
          className="rounded-md bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500"
        >
          Ver estructura base
        </button>
      </div>

      <div className="mt-6 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {MODULOS.map((m) => (
          <article
            key={m.spec}
            className="rounded-lg border border-slate-200 bg-white p-4"
          >
            <p className="font-medium text-slate-900">{m.nombre}</p>
            <p className="mt-1 text-xs text-slate-500">
              {m.spec} · {m.fase}
            </p>
            <span className="mt-3 inline-block rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-medium text-amber-800">
              Pendiente
            </span>
          </article>
        ))}
      </div>

      <div className="mt-6 rounded-lg border border-slate-200 bg-white p-5">
        <h2 className="text-sm font-semibold text-slate-900">
          Ejemplo de patrones (spec-005 los usará de verdad)
        </h2>
        <div className="mt-3 flex items-center gap-3">
          <StatusBadge estado="En preparación" />
          <StatusBadge estado="Entregado" />
        </div>
        <div className="mt-4">
          <Timeline
            items={[
              {
                etiqueta: 'Pedido registrado',
                detalle: 'Ejemplo visual del componente Timeline.',
              },
            ]}
          />
        </div>
      </div>

      <Drawer
        open={drawerOpen}
        title="Estructura base del proyecto"
        onClose={() => setDrawerOpen(false)}
      >
        <div className="space-y-4 text-sm text-slate-600">
          <div>
            <h3 className="font-medium text-slate-900">Backend (.NET 10)</h3>
            <ul className="mt-1 list-disc pl-5">
              <li><code>BovedaWMS.Api</code>: HTTP, CORS y `/health`.</li>
              <li><code>BovedaWMS.Application</code>: casos de uso por módulo.</li>
              <li><code>BovedaWMS.Domain</code>: reglas puras, sin dependencias.</li>
              <li><code>BovedaWMS.Infrastructure</code>: EF Core + Npgsql (Neon) e Identity.</li>
            </ul>
          </div>
          <div>
            <h3 className="font-medium text-slate-900">Frontend (React + TS + Vite)</h3>
            <ul className="mt-1 list-disc pl-5">
              <li>Rutas y guardas por rol en <code>src/app</code> y <code>src/auth</code>.</li>
              <li>Features por módulo en <code>src/features</code>.</li>
              <li>Drawer lateral y alertas tipo SweetAlert como patrones base.</li>
            </ul>
          </div>
          <p>
            Detalle completo en <code>docs/architecture/</code>. Sin
            funcionalidades de negocio hasta aprobar cada spec.
          </p>
        </div>
      </Drawer>
    </section>
  )
}
