# Spec 003: Productos y lotes

- Estado: En revisión
- Fecha: 2026-12-17

## Contexto y problema

Pedidos e Inventario necesitan un catálogo estable de artículos. Hoy no
existe: cada pedido referenciaría texto libre y el stock no tendría clave.
Hace falta el catálogo del módulo Catálogo con SKU único y lotes opcionales.

## Objetivo comprobable

El Administrador puede mantener el catálogo sin código: productos dados de
alta con SKU único por empresa, buscables por nombre, SKU o código de
barras (como texto), y lotes asociados cuando el producto los controla.

## Alcance y «no tocar»

- Incluye:
  - CRUD de productos: SKU, nombre, descripción, unidad de medida,
    código de barras (dato, R-10), `requiere_lote`, activo.
  - CRUD de lotes por producto: código, fecha de elaboración y
    vencimiento opcionales, activo.
  - Búsqueda rápida para formularios de Pedidos/Inventario:
    `q` por nombre, SKU o código de barras, solo productos activos.
- No incluye:
  - Precios, impuestos, proveedores, imágenes ni variantes/atributos.
  - Lectura de códigos de barras con lector (Fase 3; R-10).
  - Bloqueo de movimientos por lote vencido (solo se muestra el dato).
  - Stock: eso es spec-006.
- No tocar:
  - Unicidades ni filtro por empresa (R-12).
  - Códigos generados por terceros: el SKU lo carga el usuario tal cual.

## Reglas y contratos

- Unicidades: `(empresa_id, sku)`; `(empresa_id, producto_id, código)` en
  lotes. Choque → 409.
- Baja lógica: producto/lote con referencias (líneas, stock, movimientos)
  se desactiva, no se borra.
- R-10: el código de barras es texto buscable; sin lector en esta fase.
- Contratos: `GET/POST /api/v1/productos`, `PUT /api/v1/productos/{id}`,
  `GET/POST /api/v1/productos/{id}/lotes`, `GET /api/v1/productos/buscar?q=`.
  Escritura solo Administrador; lectura, personal interno (y Cliente/
  Transportista en sus pantallas vía los endpoints de sus módulos).

## Escenarios / criterios de aceptación

- CA-01: Dado un producto nuevo válido, cuando el Administrador lo crea,
  entonces queda activo y aparece en la búsqueda de formularios.
- CA-02: Dado un SKU duplicado en la empresa, cuando intenta crearlo,
  entonces recibe 409 y el producto existente no cambia.
- CA-03: Dado un producto con `requiere_lote = true`, cuando se le crea un
  lote con vencimiento, entonces el lote queda asociado y visible.
- CA-04: Dado un producto desactivado, cuando se busca su SKU/código de
  barras, entonces no aparece en las búsquedas de formularios (sí en el
  listado de administración).
- CA-05: Dado un Operario, cuando intenta crear un producto, entonces
  recibe 403.

## Diseño de la solución

Ref.: `modulos.md` (§3), `modelo-de-datos.md` (Catálogo),
`diseno-interfaz.md` (pantalla Productos y lotes).

- Backend: módulo Catálogo; búsqueda con coincidencia parcial insensible
  a mayúsculas sobre nombre/SKU/código de barras, top 20 para selects.
- Frontend: tabla filtrable; alta/edición y lotes en **drawer lateral**
  (edición rápida, pocos pasos); desactivar con alerta tipo SweetAlert.
- El componente de búsqueda de producto se reutiliza en spec-004 y
  spec-006 sin rediseñarlo.

## Plan de ejecución

- [ ] 0. Puerta: spec-002 aprobada (empresa existente).
- [ ] T1. Modelo `productos`/`lotes` + migración. Verificación: unicidades
      en BD.
- [ ] T2. CRUD, búsqueda y guardas de baja lógica. Verificación: CA-01…
      CA-05.
- [ ] T3. Frontend: tabla, drawer de producto, sección de lotes en el
      detalle. Verificación: alta completa en ≤1 minuto guiado.
- [ ] T4. Pruebas de integración (unicidades y búsqueda); commit en `main`.
- Riesgos: códigos de barras repetidos entre productos distintos (se
  permite: no es único por diseño, solo es un dato de búsqueda).
