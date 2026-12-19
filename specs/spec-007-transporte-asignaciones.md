# Spec 007: Asignación a transportistas y panel del transportista

- Estado: En revisión
- Fecha: 2026-12-17
- Fase: 2

## Contexto y problema

Preparado un pedido (spec-005), hoy el reparto se coordina fuera del
sistema: nadie registra a quién se entregó, a qué hora debía recogerse ni
cuándo se entregó. Esta spec crea el dato maestro de transportistas, la
asignación con horarios programados y el panel con el que el transportista
registra sus hitos.

## Objetivo comprobable

Un Supervisor asigna un pedido `Preparado` a un transportista con ventanas
de recogida y entrega en menos de 1 minuto; el transportista ve solo sus
asignaciones y registra recogido/en ruta/entregado con un toque por hito,
quedando todo en la trazabilidad del pedido.

## Alcance y «no tocar»

- Incluye:
  - CRUD de transportistas (persona/empresa, contacto, vehículo opcional,
    activo).
  - Cuenta de usuario del transportista creada por el Administrador y
    vinculada (`transportista_id`, ver modelo-de-datos.md); acceso con
    los mismos dos métodos de la spec-001.
  - Asignar pedido `Preparado` → `Asignado a transportista`, con ventana
    de recogida y ventana de entrega programadas (inicio/fin obligatorios,
    inicio ≤ fin).
  - Cancelar asignación (vuelve el pedido a `Preparado`, con motivo).
  - Panel «Mis asignaciones»: lista por día y detalle con grandes botones
    de hito; salida de incidencias desde el panel.
  - Cada hito reutiliza el endpoint de transiciones de la spec-005 con
    actor = transportista asignado.
- No incluye:
  - Rutas multi-parada ni optimización (Fase 3): MVP, 1 asignación = 1
    pedido en curso.
  - GPS/ubicación en vivo, pagos, firma de entrega, foto de prueba.
  - Notificaciones al transportista (Fase 3); se entera entrando al panel.
  - Reasignar un pedido ya `Recogido` o posterior.
- No tocar:
  - Mapa de transiciones de la spec-005 (se reutiliza, no se redefine;
    solo cambia el actor autorizado en esta fase).
  - Tablas/pantallas internas de Fase 1 salvo la sección de asignación en
    el detalle del pedido.

## Reglas y contratos

- R-08: el transportista solo ve y actúa sobre sus asignaciones.
- R-09: `Asignado → Recogido → En ruta → Entregado` solo por el
  transportista asignado (o personal interno en Fase 1, spec-005);
  un pedido entregado no admite nueva asignación.
- Ventanas: recogida y entrega con inicio/fin obligatorios y válidos
  (fin ≥ inicio); fuera de ventana se permite actuar igual (sin bloqueo
  por horario en el MVP, solo se muestra lo programado).
- Contratos: `GET/POST /api/v1/transportistas`, `PUT /{id}`;
  `POST /api/v1/pedidos/{id}/asignacion` `{transportistaId,
  recogidaInicio, recogidaFin, entregaInicio, entregaFin}`;
  `POST /api/v1/pedidos/{id}/asignacion/cancelar` `{motivo}`;
  `GET /api/v1/mis-asignaciones` (rol Transportista) y reutilización de
  `POST /api/v1/pedidos/{id}/transiciones` para hitos.

## Escenarios / criterios de aceptación

- CA-01: Dado un pedido `Preparado`, cuando el Supervisor lo asigna con
  transportista y ambas ventanas, entonces el pedido pasa a `Asignado`,
  la asignación queda visible para ese transportista y el evento consta
  en la línea de tiempo.
- CA-02: Dado un pedido `En preparación`, cuando se intenta asignarlo,
  entonces recibe 409 (solo desde `Preparado`).
- CA-03: Dado el transportista asignado autenticado, cuando ve «Mis
  asignaciones», entonces solo aparecen las suyas, ordenadas por la
  recogida programada más próxima.
- CA-04: Dado el transportista asignado, cuando pulsa «Recogido» y luego
  «En ruta» y «Entregado» (cada uno desde su estado), entonces cada hito
  avanza el pedido y deja su evento; otro transportista no puede hacerlo
  (403).
- CA-05: Dado un pedido `Entregado`, cuando se intenta asignarlo de nuevo,
  entonces recibe 409.
- CA-06: Dado un pedido `Asignado` sin recoger, cuando el Supervisor
  cancela la asignación con motivo, entonces el pedido vuelve a
  `Preparado` y el evento registra el motivo.
- CA-07: Dada una ventana con fin anterior al inicio, cuando se intenta
  asignar, entonces recibe 400 señalando el campo.

## Diseño de la solución

Ref.: `modulos.md` (§7–§8), `modelo-de-datos.md` (Transporte),
`spec-005` (transiciones), `diseno-interfaz.md` (Asignaciones).

- Backend: servicio de Transporte dueño de la asignación (unicidad de
  asignación vigente por pedido); las transiciones de hitos delegan en el
  motor de la spec-005 con actor Transportista.
- Frontend interno: en el detalle del pedido, sección «Transporte» con
  botón que abre **drawer lateral** (transportista + 4 fechas/horas);
  cancelar asignación con motivo en el mismo drawer.
- Frontend transportista: ruta `/mis-asignaciones` móvil-primero,
  tarjetas por asignación con ventana y botón grande del siguiente hito;
  confirmar «Entregado» con alerta centrada tipo SweetAlert; incidencia
  en drawer lateral con nota.
- Cuenta vinculada: el Administrador crea el usuario (spec-001) y lo
  enlaza al transportista; sin enlace no hay panel (403 en mis-asignaciones).

## Plan de ejecución

- [ ] 0. Puerta: spec-005 aprobada (y Fase 1 desplegada o en uso).
- [ ] T1. Modelo `transportistas`/`asignaciones_transporte` + migración;
      enlace usuario↔transportista. Verificación: unicidad de asignación
      vigente.
- [ ] T2. API: CRUD transportistas, asignar/cancelar, mis-asignaciones;
      actores de hitos. Verificación: CA-01…CA-07.
- [ ] T3. Frontend interno: sección Transporte + drawer de asignación.
      Verificación: asignación completa en ≤1 minuto.
- [ ] T4. Frontend transportista: panel móvil + hitos con confirmación.
      Verificación: flujo completo con cuenta de transportista de prueba
      en un teléfono/emulador.
- [ ] T5. Pruebas de integración (aislamiento R-08 entre transportistas);
      commit en `main`.
- Riesgos: cuentas de transportistas externos sin correo Google — mitigado
  porque la spec-001 ya soporta correo/contraseña creada por el admin.
