# Spec 004: Pedidos manuales y líneas

- Estado: En revisión
- Fecha: 2026-12-17 (enmienda 2026-12-22: ventana de entrega solo fecha,
  editor de líneas con unidad y cantidades validadas contra la unidad del
  producto, selects con Downshift, ADR-0008 y ADR-0009)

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
- El número visible lo genera el servidor con formato
  `PED-AAAA-NNNN` (p. ej. `PED-2026-0001`), único por empresa y año; el
  correlativo reinicia cada año natural. Nunca lo envía el cliente.
- Cliente: `nombre` y `tipo` (`persona`/`empresa`) obligatorios; email,
  teléfono y dirección opcionales (la dirección de entrega se guarda en el
  pedido).
- Si el alta repite un producto en varias líneas, el servidor agrupa y suma
  las cantidades en una sola línea antes de guardar.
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

## Enmienda 2026-12-22 — Fechas sin hora, editor de líneas y selects con Downshift

- **Motivo:** la ventana de entrega con hora no aportaba valor operativo (se
  planifica por fecha); el editor de líneas debía impedir duplicados,
  mostrar la unidad y respetar la configuración de cantidades de cada
  unidad (ADR-0009); y todos los selects debían tener búsqueda accesible
  (ADR-0008).
- **Reglas/contratos:**
  - Ventana de entrega **solo fecha** (`DateOnly`): `ventanaEntregaInicio`
    y `ventanaEntregaFin` viajan como `YYYY-MM-DD` (o `null`); si ambas
    existen, `fin >= inicio` (400 `PEDIDOS_DATOS_INVALIDOS`). Migración
    `PedidosFechaEntregaSoloFecha` convierte las columnas a `date`.
  - **R-04 ampliada (ADR-0009):** cada línea exige producto activo y
    cantidad que cumpla la configuración de la unidad del producto en la
    empresa: cantidad ≥ `cantidadMinima`, múltiplo de `incremento` y con
    como máximo `decimales` decimales (unidades enteras sin decimales). Al
    agrupar líneas repetidas se valida cada línea y el total resultante;
    incumplimiento → 400 `PEDIDOS_DATOS_INVALIDOS` con el motivo.
  - Contrato de línea: `pedidoLinea` expone `unidadMedidaId`,
    `unidadMedida` (código), `unidadMedidaNombre`, `decimales`,
    `cantidadMinima` e `incremento`; el alta/edición sigue recibiendo
    `{ productoId, cantidad }`. Los DTO de pedido exponen fechas
    `YYYY-MM-DD`.
  - **Editor de líneas (pantalla de alta/edición):** fila de entrada con
    producto (`BuscadorProducto` con Downshift) + cantidad + botón
    «Agregar»; un producto ya agregado desaparece del selector. Cada línea
    agregada muestra producto, SKU, unidad visible, cantidad con botones
    `−` / `+` que suman/restan `incremento` respetando `cantidadMinima` y
    botón «Quitar»; la cantidad se valida al agregar y al guardar.
  - **Selects:** todos los selects del frontend (cliente, almacén, filtros,
    rol, etc.) usan `SelectAutocomplete` con Downshift (ADR-0008).
- **Criterios añadidos:**
  - CA-07: Dado un pedido, cuando se envía una ventana de entrega con
    `ventanaEntregaInicio = 2026-12-24` y `ventanaEntregaFin = 2026-12-23`,
    entonces responde 400; con fechas válidas se guardan y devuelven sin
    hora; el formulario usa campos de fecha sin hora.
  - CA-08: Dado un producto con unidad configurada (p. ej. mínimo 0.5,
    incremento 0.5, 1 decimal), cuando se agrega una línea con cantidad
    menor al mínimo, con más decimales o fuera de incremento, entonces el
    servidor responde 400 con el motivo; cantidades válidas se guardan y el
    editor no permite volver a elegir el mismo producto en otra línea.
  - CA-09: Dados los selects de la aplicación (incluidos filtros), cuando
    se escribe en ellos, entonces filtran opciones con teclado y clic según
    `SelectAutocomplete` (Downshift).
- **Diseño:** `docs/decisions/ADR-0008-...md`,
  `docs/decisions/ADR-0009-...md`, `modelo-de-datos.md` (pedidos),
  `api-rest.md` (pedidos), `diseno-interfaz.md` (alta de pedido y selects).
- **Plan añadido:**
  - [ ] T5. **Enmienda 2026-12-22:** migración
        `PedidosFechaEntregaSoloFecha`, R-04 contra configuración de unidad,
        DTO con fechas `DateOnly` y datos de unidad en líneas, pruebas.
  - [ ] T6. **Enmienda 2026-12-22:** `SelectAutocomplete` con Downshift y
        migración de todos los selects; `BuscadorProducto` con Downshift y
        exclusión de productos ya agregados; editor de líneas con unidad,
        `−`/`+` y Quitar; fechas sin hora en frontend.

## Plan de ejecución

- [x] 0. Puerta: spec-002 y spec-003 aprobadas.
- [x] T1. Modelo `clientes`, `pedidos`, `pedido_lineas` +
      `eventos_trazabilidad` (solo inserción del evento inicial) +
      migración `PedidosManualesYTrazabilidad` (aplicada en la Neon de
      desarrollo); número `PED-AAAA-NNNN` por empresa/año con guarda de
      unicidad. Verificación: unicidad por empresa, numeración y
      agrupación de líneas repetidas (pruebas `PedidosServiceTests`).
- [x] T2. API de clientes y de pedidos (crear/listar/detalle/editar con
      guarda de estado) + `ReferenciasAlmacen` para pedidos abiertos.
      Verificación: CA-01, CA-02, CA-04, CA-05.
- [x] T3. Frontend: alta en pantalla única, drawer de cliente nuevo,
      buscador de productos reutilizado, lista filtrable, detalle y
      pantalla de clientes. Verificación: `npm run build` en verde;
      CA-03 pendiente de verificación en navegador.
- [x] T4. Pruebas de servicio e integración de CA-01…CA-06
      (`PedidosServiceTests`, `PedidosIntegracionTests`): 41/41 en verde.
      Commit en `main` pendiente de autorización del responsable.
- Riesgos: crecimiento de secuencias de número con empresas futuras —
  se mitiga con unicidad compuesta (empresa, número), sin correlativos
  sin huecos garantizados.
