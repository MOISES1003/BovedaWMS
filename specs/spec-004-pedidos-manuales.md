# Spec 004: Pedidos manuales y líneas

- Estado: En revisión
- Fecha: 2026-12-17

## Contexto y problema

El MVP carga pedidos manualmente (R-05), pero todavía no hay forma de
registrarlos: se necesita el alta de pedidos con cliente, almacén de
origen y líneas, con su primer evento de trazabilidad. Los estados y
transiciones se definen en la spec-005; aquí nace el pedido.

## Objetivo comprobable

Un Supervisor registra un pedido manual completo (cliente, almacén,
dirección y ≥1 línea válida) en una sola pantalla, en menos de 2 minutos,
y el pedido queda en estado `Registrado` con su evento inicial auditado.

## Alcance y «no tocar»

- Incluye:
  - Clientes como dato maestro mínimo: listado, alta rápida y edición
    (nombre/tipo/contacto/dirección). **Sin** cuenta de usuario (eso es
    spec-008).
  - Alta de pedido: cliente, almacén de origen, dirección de entrega,
    ventana de entrega opcional, notas y líneas (producto + cantidad).
  - Número visible único por empresa, generado por el servidor.
  - Edición completa solo mientras el pedido está `Registrado`.
  - Consulta: listado filtrable y detalle con líneas.
  - Evento inicial de trazabilidad al crear (actor = creador).
- No incluye:
  - Importación CSV/Excel (Fase 3), precios ni totales monetarios.
  - Reserva/descuento de stock al crear (eso es spec-006).
  - Transiciones de estado (spec-005), asignación de transportista
    (spec-007) ni portal del cliente (spec-008).
  - Edición de pedidos validados o posteriores.
- No tocar:
  - Ciclo de vida y tabla de transiciones (spec-005).
  - Reglas R-03/R-04/R-05/R-12.

## Reglas y contratos

- R-03: un pedido pertenece a una empresa y a un único almacén de origen
  (debe estar activo y ser de la empresa).
- R-04: al menos una línea; cantidad > 0 por línea; producto activo.
- R-05: carga exclusivamente manual en esta fase.
- El número visible lo genera el servidor (formato a fijar en T1, único
  por empresa); nunca lo envía el cliente.
- Contratos: `GET/POST /api/v1/clientes`, `PUT /api/v1/clientes/{id}`;
  `POST /api/v1/pedidos`, `GET /api/v1/pedidos` (filtros `estado`,
  `almacenId`, `clienteId`, `search`), `GET /api/v1/pedidos/{id}`,
  `PUT /api/v1/pedidos/{id}` (solo `Registrado`). Alta/edición:
  Supervisor/Administrador; el Operario solo consulta.

## Escenarios / criterios de aceptación

- CA-01: Dado un Supervisor, cuando crea un pedido válido, entonces
  queda `Registrado` con número único, líneas guardadas y evento inicial
  con su usuario y fecha.
- CA-02: Dado un pedido sin líneas o con cantidad 0, cuando intenta
  guardarlo, entonces recibe 400 con el campo/línea afectado y no se
  crea nada.
- CA-03: Dado un cliente inexistente en el catálogo, cuando en el alta de
  pedido usa «nuevo cliente», entonces lo crea en un drawer lateral sin
  perder lo ya tecleado del pedido.
- CA-04: Dado un almacén inactivo o de otra empresa, cuando lo elige como
  origen, entonces el servidor rechaza el alta (400/404 según api-rest).
- CA-05: Dado un pedido ya `Validado`, cuando intenta editarlo, entonces
  recibe 409.
- CA-06: Dado un Operario, cuando intenta crear un pedido, entonces
  recibe 403 (sí puede consultar el listado).

## Diseño de la solución

Ref.: `modulos.md` (§5 y §6), `modelo-de-datos.md` (pedidos),
`diseno-interfaz.md` (alta de pedido, pantalla única), `spec-003`
(buscador de productos).

- Backend: Pedidos crea pedido + líneas + evento inicial en **una
  transacción** (R-01). El número se genera en servidor dentro de la
  misma transacción.
- Frontend: pantalla única de alta (no wizard): datos generales arriba,
  líneas dinámicas con buscador de producto (spec-003), agregar/quitar
  fila en un clic. Cliente nuevo = drawer lateral. Errores de validación
  junto al campo; guardado con toast, sin alertas innecesarias.
- Listado filtrable con `StatusBadge`; el detalle deja los botones de
  acción para la spec-005.

## Plan de ejecución

- [ ] 0. Puerta: spec-002 y spec-003 aprobadas.
- [ ] T1. Modelo `clientes`, `pedidos`, `pedido_lineas` +
      `eventos_trazabilidad` (solo inserción del evento inicial) +
      migración; fijar formato de número. Verificación: unicidad por
      empresa.
- [ ] T2. API de clientes y de pedidos (crear/listar/detalle/editar con
      guarda de estado). Verificación: CA-01, CA-02, CA-04, CA-05.
- [ ] T3. Frontend: alta en pantalla única, drawer de cliente nuevo,
      buscador de productos reutilizado. Verificación: CA-03 en
      navegador.
- [ ] T4. Pruebas de integración de CA-01…CA-06; commit en `main`.
- Riesgos: crecimiento de secuencias de número con empresas futuras —
  se mitiga con unicidad compuesta (empresa, número), sin correlativos
  sin huecos garantizados.
