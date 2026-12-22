# Especificaciones — BovedaWMS

## Propósito

`specs/` contiene las especificaciones de las funcionalidades del proyecto.
En Spec-Driven Development (SDD), ninguna funcionalidad se implementa sin una
spec aprobada.

## Formato de una spec (obligatorio)

Toda spec lleva estas secciones, en este orden:

1. **Contexto y problema** — qué pasa hoy y a quién afecta.
2. **Objetivo comprobable** — resultado medible, verificable al terminar.
3. **Alcance y «no tocar»** — qué incluye, qué queda fuera y qué áreas no
   deben modificarse en esta funcionalidad.
4. **Reglas y contratos** — reglas de negocio (códigos `R-NN`),
   restricciones de datos, permisos y contratos de API aplicables.
5. **Escenarios / criterios de aceptación** — escenarios verificables
   (`CA-NN`), redactados de forma comprobable.
6. **Diseño de la solución** — cómo se implementará a nivel de componentes:
   endpoints, tablas, pantallas y flujo, con referencias a arquitectura y
   ADR. Es diseño, no código.
7. **Plan de ejecución** — pasos ordenados (modelo → API → frontend →
   pruebas → docs), verificación por paso, riesgos y dependencias. Sirve
   de checklist de implementación.

## Cómo crear una spec

Crear `specs/spec-<nnn>-<nombre-funcionalidad>.md` rellenando la plantilla
de abajo. Lo no definido se marca **pendiente**; nunca se inventa.

```markdown
# Spec NNN: Título

- Estado: Borrador | En revisión | Aprobada
- Fecha: YYYY-MM-DD

## Contexto y problema

## Objetivo comprobable

## Alcance y «no tocar»

- Incluye:
- No incluye:
- No tocar: (áreas/contratos que esta spec no modifica)

## Reglas y contratos

## Escenarios / criterios de aceptación

- CA-01: Dado…, cuando…, entonces…

## Diseño de la solución

## Plan de ejecución

- [ ] Paso 1 …
- [ ] Verificación: …
```

## Estado y backlog propuesto

| Spec | Título | Fase | Estado |
| --- | --- | --- | --- |
| [spec-001](spec-001-autenticacion-y-roles.md) | Autenticación y roles (Google + correo/JWT) | 1 | Aprobada |
| [spec-002](spec-002-empresa-almacenes-ubicaciones.md) | Empresa, almacenes, zonas / áreas y puntos de almacenaje | 1 | Aprobada |
| [spec-003](spec-003-productos-y-lotes.md) | Productos y lotes | 1 | Aprobada |
| [spec-004](spec-004-pedidos-manuales.md) | Pedidos manuales y líneas | 1 | En revisión (implementada; pendiente de revisión de cierre) |
| [spec-005](spec-005-estados-y-trazabilidad.md) | Estados del pedido y trazabilidad | 1 | En revisión |
| [spec-006](spec-006-inventario-y-movimientos.md) | Inventario y movimientos | 1 | En revisión |
| [spec-007](spec-007-transporte-asignaciones.md) | Asignación a transportistas y horarios | 2 | En revisión |
| [spec-008](spec-008-portal-cliente.md) | Portal del cliente | 2 | En revisión |
| [spec-009](spec-009-empresa-y-onboarding.md) | Empresa y onboarding | 1 | En revisión (implementada; pendiente de revisión de cierre) |

Estados de una spec: **Borrador** (redactándose), **En revisión** (pendiente
de que el responsable la revise) y **Aprobada** (revisada y confirmada por
el responsable). Al terminar la implementación de una spec, el agente pide
al responsable que la revise; solo tras su confirmación se marca como
**Aprobada** (ver `docs/development/README.md`).

Las specs 001, 002 y 003 están aprobadas e implementadas (con enmiendas
fechadas del 2026-12-21 y 2026-12-22: taxonomía de zonas y puntos,
unidades de medida maestras y configuración por empresa; ADR-0008 y
ADR-0009). La spec-009 se añadió el 2026-12-20 para dar cobertura propia al
onboarding de empresa ya implementado con ADR-0006 y está pendiente de
revisión de cierre. La spec-004 está implementada y en revisión del
responsable (sin aprobar). El
resto está redactado con el formato obligatorio y pendiente de revisión y
aprobación, en orden; ninguna se implementa sin aprobación (o autorización
expresa del responsable para implementarla y revisarla al final). El número
es el orden de construcción (convención plana global: las tareas pequeñas
viven en el plan de ejecución de cada spec).

## Relación con la documentación

- Visión y alcance: [`../docs/product/vision-y-alcance.md`](../docs/product/vision-y-alcance.md)
- Usuarios y roles: [`../docs/product/usuarios-y-roles.md`](../docs/product/usuarios-y-roles.md)
- Arquitectura: [`../docs/architecture/README.md`](../docs/architecture/README.md)
- Decisiones: [`../docs/decisions/`](../docs/decisions/README.md)
- Reglas de negocio: [`../docs/business/ciclo-de-vida-y-reglas.md`](../docs/business/ciclo-de-vida-y-reglas.md)
