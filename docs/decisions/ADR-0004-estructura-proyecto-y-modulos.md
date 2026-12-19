# ADR-0004: Estructura de proyectos backend/frontend y organización por módulos

- Estado: Aceptado
- Fecha: 2026-12-17

## Contexto

Sin código todavía, hay que fijar cómo se organizará la solución para el
primer scaffolding (Fase 1). El proyecto es personal y el stack ya está
decidido (ADR-0001): se prima la simplicidad frente a la flexibilidad de un
sistema distribuido.

## Opciones consideradas

1. Un proyecto por módulo (un proyecto .NET por cada módulo del monolito):
   límites duros entre módulos, pero mucha más burocracia para un proyecto
   personal (muchos proyectos, referencias circulares al crecer).
2. **Proyectos por capa Clean, módulos como carpetas dentro de cada capa:**
   una solución .NET con `Api`, `Application`, `Domain` e `Infrastructure`;
   dentro de cada capa, una carpeta por módulo (Identidad, Catálogo,
   Almacén, Inventario, Pedidos, Trazabilidad, Transporte).
3. Un único proyecto monolítico sin capas: rápido de crear, pero mezcla
   dominio, casos de uso e infraestructura y contradice ADR-0001.

## Decisión propuesta

- Backend (solución .NET 10), nombres **propuestos** pendientes de aprobar:
  - `BovedaWMS.Api` — HTTP, auth (ADR-0002), controllers REST por módulo.
  - `BovedaWMS.Application` — casos de uso por módulo.
  - `BovedaWMS.Domain` — entidades, agregados (Pedido como agregado raíz) y
    reglas puras; sin dependencias de infraestructura.
  - `BovedaWMS.Infrastructure` — EF Core + Npgsql sobre Neon, Identity,
    correo externo de Google.
- Frontend: proyecto único React + TypeScript + Vite, organizado por
  módulos/pantallas equivalentes a los del backend.
- DDD progresivo: se modelan primero los agregados obvios (Pedido,
  Inventario) y se refina con las specs, sin crear abstracciones vacías.

Estructura de carpetas aproximada (propuesta):

```text
src/
  backend/
    BovedaWMS.Api/
    BovedaWMS.Application/
    BovedaWMS.Domain/
    BovedaWMS.Infrastructure/
  frontend/ (React + TS + Vite)
```

## Consecuencias

- Positivo: alineado con ADR-0001, navegable para una persona, límites de
  módulo visibles por carpetas y casos de uso.
- Coste: los límites entre módulos son por convención (sin proyectos
  separados); se refuerzan con revisiones y, si el sistema crece, se puede
  extraer un módulo a su propio proyecto sin cambiar APIs.
- **Pendiente:** la aprobación de este ADR es requisito previo al primer
  scaffolding de código (junto con la spec-001 aprobada).
