# Spec 006: Inventario y movimientos

- Estado: En revisión
- Fecha: 2026-12-17

## Contexto y problema

Ya hay estructura (spec-002) y catálogo (spec-003), pero el sistema no sabe
qué hay ni dónde. Preparar un pedido sin existencias visibles obliga a
contar a mano. Esta spec crea el libro de existencias: saldos por
producto/almacén/ubicación/lote alimentados solo por movimientos (R-06).

## Objetivo comprobable

El Operario puede registrar una entrada, una salida (opcionalmente ligada
a un pedido) y un ajuste con motivo en menos de 1 minuto desde la pantalla
de Inventario, y el saldo resultante es exactamente la suma de movimientos
— nuncaeditable directo.

## Alcance y «no tocar»

- Incluye:
  - Saldos (`inventarios`) calculados/mantenidos por movimientos, con
    unicidad (producto × almacén × ubicación × lote) del modelo de datos.
  - Movimientos: `entrada`, `salida` (con `pedido_id` opcional) y
    `ajuste` (cantidad con signo) — siempre con motivo y usuario (R-02).
  - Consulta de existencias y de movimientos con filtros (almacén,
    producto, ubicación, lote, pedido, tipo, fechas).
  - Guarda de saldo: ninguna salida/ajuste puede dejar saldo negativo.
  - Si el producto `requiere_lote`, el movimiento exige lote; si no, lote
    va vacío.
- No incluye:
  - Descuento automático de stock al cambiar estados (spec-005 mueve
    estados; la salida de almacén se registra aquí, referenciando el
    pedido). Sin reservas de stock en el MVP.
  - Transferencias entre almacenes/ubicaciones (Fase 3: serán dos
    movimientos o un tipo nuevo, se define entonces).
  - Conteo físico/cíclico, caducidades bloqueantes, lector de barras.
- No tocar:
  - Transiciones de pedido (spec-005) ni catálogo (spec-003).
  - Saldos a mano: no hay endpoint de edición de `cantidad`.

## Reglas y contratos

- R-06: el stock solo cambia por movimientos; todo movimiento lleva
  motivo, usuario y fecha, y es append-only.
- R-07: la clave de saldo es producto + almacén + punto de almacenaje
  (tabla `ubicaciones`) + lote. El punto de almacenaje siempre está
  presente y lo crea el Administrador en su catálogo (spec-002, sin
  siembra `GENERAL`).
- Salida/ajuste que dejaría saldo < 0 → 409 `STOCK_INSUFICIENTE` con el
  saldo actual en el detalle (nunca dejar negativo).
- Contratos: `GET /api/v1/inventario` (filtros), `GET /api/v1/inventario/movimientos`,
  `POST /api/v1/inventario/movimientos` `{tipo, productoId, almacenId,
  ubicacionId, loteId?, cantidad, motivo, pedidoId?}`.
  Registrar movimientos: Operario/Administrador; consultar: personal
  interno.

## Escenarios / criterios de aceptación

- CA-01: Dado un producto sin saldo, cuando el Operario registra una
  entrada de 10 en un punto de almacenaje activo, entonces la existencia
  muestra 10 y el movimiento queda en el historial con su usuario.
- CA-02: Dado saldo 10, cuando registra una salida de 4 ligada a un
  pedido, entonces el saldo queda 6 y el movimiento referencia el pedido.
- CA-03: Dado saldo 6, cuando intenta una salida de 7, entonces recibe
  409 con el saldo actual y el saldo no cambia.
- CA-04: Dado un producto con `requiere_lote`, cuando registra un
  movimiento sin lote, entonces recibe 400 señalando el campo.
- CA-05: Dado un ajuste de −2 con motivo «merma», cuando se registra,
  entonces el saldo baja en 2 y el libro conserva el ajuste con su motivo.
- CA-06: Dado un Supervisor, cuando intenta registrar un movimiento,
  entonces recibe 403 (solo Operario/Administrador registran).

## Diseño de la solución

Ref.: `modulos.md` (§4), `modelo-de-datos.md` (Inventario),
`api-rest.md`, `diseno-interfaz.md` (Inventario: existencias/movimientos).

- Backend: un servicio transaccional por movimiento — valida saldo,
  aplica delta al saldo (creándolo si es la primera entrada) e inserta el
  movimiento, todo o nada. Índices únicos parciales para lote nulo
  (modelo-de-datos.md).
- Frontend: tabla de existencias filtrable; «Registrar movimiento» abre
  **drawer lateral** con tipo segmentado, buscador de producto (spec-003),
  selects encadenados almacén → zona / área → punto de almacenaje → lote
  (solo activos, seleccionados del catálogo de la empresa; no se escribe
  a mano). Si el almacén no tiene zonas / áreas o puntos de almacenaje
  activos, muestra un aviso con acceso a la pantalla Almacenes para
  crearlos y no permite guardar. Guardar muestra el nuevo saldo (toast),
  sin recargar la pantalla.
- El detalle del pedido (spec-005) enlaza a los movimientos de ese pedido.

## Plan de ejecución

- [ ] 0. Puerta: spec-002 y spec-003 aprobadas.
- [ ] T1. Modelo `inventarios`/`movimientos_inventario` + migración con
      índices únicos (incl. parcial sin lote). Verificación: esquema y
      unicidades en BD.
- [ ] T2. Servicio de movimientos (transaccional, guarda de saldo
      negativo, regla de lote). Verificación: CA-01…CA-06 en integración.
- [ ] T3. Frontend: existencias + historial + drawer de movimiento.
      Verificación: entrada y salida completas solo con teclado/ratón en
      ≤1 minuto.
- [ ] T4. Pruebas de concurrencia básica (dos salidas simultáneas no
      dejan saldo negativo); commit en `main`.
- Riesgos: condiciones de carrera al decrementar el mismo saldo; se
  mitiga con transacción serializable por fila/controles optimistas en
  T2, sin bloquear toda la tabla.
