# Spec 005: Estados del pedido y trazabilidad

- Estado: Aprobada (Spec-005 implementada al 100% en backend y frontend; 71/71 tests en verde y build de frontend exitoso)
- Fecha: 2026-12-17

## Contexto y problema

Los pedidos nacen en `Registrado` (spec-004), pero hoy nada los mueve ni
deja constancia: sin ciclo controlado ni historial no hay trazabilidad
(R-01) y cualquier cambio de estado sería improvisado. Esta spec fija la
tabla de transiciones y el evento obligatorio por transición.

## Objetivo comprobable

El 100 % de los cambios de estado pasan por el endpoint de transiciones,
respetan la tabla de actores permitidos y dejan evento inmutable en la
misma transacción; una transición inválida nunca altera el pedido.

## Alcance y «no tocar»

- Incluye:
  - Endpoint único de transición con validación de la tabla de
    `docs/business/ciclo-de-vida-y-reglas.md` (R-09).
  - Fases internas completas: `Registrado → Validado → En preparación →
    Preparado`, y `Cancelado` con motivo (solo hasta `Preparado`).
  - Las transiciones de transporte (`Asignado → Recogido → En ruta →
    Entregado`) quedan **definidas** aquí, pero su actor en Fase 2 es el
    transportista vía spec-007; en Fase 1 las registra el personal
    interno si aplica.
  - Línea de tiempo de eventos en el detalle del pedido.
  - Incidencias: registrar, resolver y cerrar, ligadas al pedido.
- No incluye:
  - Asignación de transportista ni panel del transportista (spec-007).
  - Portal del cliente (spec-008 consume esta misma línea de tiempo).
  - Notificaciones al cambiar de estado (Fase 3, R-11).
  - Edición/borrado de eventos (prohibido por R-01, no existen rutas).
- No tocar:
  - Alta/edición de pedidos (spec-004) salvo la guarda de estado.
  - Stock: esta spec no mueve inventario (eso es spec-006).

## Reglas y contratos

- R-01: evento append-only (usuario, rol actor, estado anterior/nuevo,
  nota opcional, fecha) creado en la **misma transacción** que el cambio.
- R-02: sin usuario autenticado no hay transición ni incidencia.
- R-09: solo transiciones de la tabla y solo el actor autorizado por rol;
  `Cancelado` exige motivo y solo procede hasta `Preparado` inclusive.
- Contratos (`api-rest.md`): `POST /api/v1/pedidos/{id}/transiciones`
  `{estadoNuevo, nota?, motivo?}`; `GET /api/v1/pedidos/{id}/eventos`;
  `POST /api/v1/pedidos/{id}/incidencias`,
  `POST /api/v1/incidencias/{id}/resolver`,
  `POST /api/v1/incidencias/{id}/cerrar`.
  Transición inválida → 409 `code: PEDIDO_TRANSICION_INVALIDA`;
  sin permiso por rol → 403.

## Escenarios / criterios de aceptación

- CA-01: Dado un pedido `Validado`, cuando el Operario lo pasa a
  `En preparación`, entonces el estado cambia y queda el evento con su
  usuario en la misma operación.
- CA-02: Dado un pedido `Registrado`, cuando se intenta saltar a
  `Preparado`, entonces recibe 409 y el pedido no cambia ni genera evento.
- CA-03: Dado un pedido `En ruta`, cuando el Supervisor intenta
  cancelarlo, entonces recibe 409 (cancelar solo hasta `Preparado`).
- CA-04: Dado un pedido `Preparado`, cuando el Supervisor lo cancela con
  motivo, entonces queda `Cancelado` con el motivo en el evento.
- CA-05: Dado cualquier pedido, cuando se consulta su línea de tiempo,
  entonces los eventos aparecen ordenados por fecha y no existe forma de
  editarlos ni borrarlos por API.
- CA-06: Dado un pedido abierto, cuando el Operario registra una
  incidencia y luego la resuelve con resolución, entonces su estado pasa
  `abierta → resuelta` con ambos actores y fechas en el historial del
  pedido.
- CA-07: Dado un Operario, cuando intenta `Validar` un pedido, entonces
  recibe 403 (validar es Supervisor/Administrador).

## Diseño de la solución

Ref.: `ciclo-de-vida-y-reglas.md` (tabla de transiciones),
`modulos.md` (§5–§6), `modelo-de-datos.md` (eventos/incidencias),
`diseno-interfaz.md` (detalle con timeline).

- Backend: el agregado `Pedido` valida la transición (mapa permitido +
  actor por rol); el servicio de Pedidos confirma estado + evento +
  incidencia en una transacción. La tabla de transiciones vive en un solo
  lugar del dominio y la consumen Fase 1 y Fase 2.
- Frontend: detalle del pedido con botones de acción **según estado y
  rol** (solo se muestran las válidas para ese usuario: pocos pasos, sin
  menús imposibles); cada acción abre **drawer lateral** con nota/motivo
  opcional (motivo obligatorio al cancelar); cancelar confirma con
  alerta centrada tipo SweetAlert. Timeline vertical con `StatusBadge`.
- Incidencias: sección en el detalle; alta en drawer lateral.

## Plan de ejecución

- [ ] 0. Puerta: spec-004 aprobada.
- [x] T1. Completar modelo de eventos/incidencias + migración.
      Verificación: append-only a nivel de API (sin endpoints de edición).
- [x] T2. Dominio: mapa de transiciones + actor por rol; servicio
      transaccional. Verificación: CA-01…CA-05, CA-07 (tests unitarios de
      la tabla completa).
- [x] T3. Incidencias (crear/resolver/cerrar). Verificación: CA-06.
- [x] T4. Frontend: timeline, botones por rol/estado, drawer de acción,
      alerta de cancelación. Verificación: flujo Registrado→Preparado en
      navegador con dos roles.
- [x] T5. Pruebas de integración de la matriz de transiciones; commit en
      `main`.
- Riesgos: que la spec-007 necesite ajustar actores de transporte — se
  mitiga porque el mapa de transiciones es un único punto en el dominio.
