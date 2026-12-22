# Spec 003: Productos y lotes

- Estado: Aprobada
- Fecha: 2026-12-17 (aprobada 2026-12-21 tras revisión del responsable;
  enmienda 2026-12-22: unidades de medida maestras y configuración por
  empresa, ADR-0009)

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

## Enmienda 2026-12-22 — Unidades de medida maestras y configuración por empresa

- **Motivo:** la unidad de medida como texto libre en `productos` permitía
  duplicados (`KG`/`kg`) y no validaba cantidades por unidad. El responsable
  aprueba el catálogo maestro global y la configuración por empresa
  (ADR-0009). Se apoya en la limpieza total de datos de desarrollo
  autorizada.
- **Reglas/contratos:**
  - `unidades_medida` (maestro global): `codigo` único normalizado a
    mayúsculas, `nombre`, `descripcion` (guía de uso), `admite_decimales`,
    `decimales_sugeridos` (0–3), `cantidad_minima_sugerida`,
    `incremento_sugerido`. Se garantiza al arrancar la API por código con
    UUID v7 generados (sin `HasData`), ampliando ADR-0006 (roles +
    unidades maestras).
  - `empresa_unidades_medida`: único `(empresa_id, unidad_medida_id)` con
    `decimales` (0–3), `cantidad_minima` (> 0), `incremento` (> 0) y
    `activo`. Las unidades con `admite_decimales = false` exigen
    `decimales = 0` y valores enteros; mínimo e incremento no pueden tener
    más decimales que los configurados. Invalidaciones → 400
    `UNIDAD_DATOS_INVALIDOS`; desactivar una unidad usada por productos
    activos → 409 `UNIDAD_EN_USO`.
  - `productos.unidad_medida` (texto) se sustituye por `unidad_medida_id`
    FK a `unidades_medida`; debe estar configurada y activa en la empresa.
    `ProductoDto` expone `unidadMedidaId`, `unidadMedida` (código),
    `unidadMedidaNombre`, `decimales`, `cantidadMinima` e `incremento`.
    Contratos de alta/edición usan `unidadMedidaId` en lugar de texto.
  - Endpoints: `GET /api/v1/unidades-medida/maestras` (Administrador, sin
    empresa requerida; catálogo maestro para onboarding),
    `GET /api/v1/unidades-medida` (unidades configuradas por la empresa;
    lectura roles internos), `PUT /api/v1/unidades-medida/{unidadMedidaId}`
    (upsert de configuración: decimales, cantidad mínima, incremento y
    activo; solo Administrador).
  - Pantalla `/unidades` (Administrador edita; resto de roles internos
    consulta): añade unidades del maestro aún no configuradas, ajusta
    decimales/mínimo/incremento y desactiva/reactiva con SweetAlert. El
    formulario de producto usa `SelectAutocomplete` (ADR-0008) con las
    unidades activas de la empresa.
- **Criterios añadidos:**
  - CA-06: Dado un Administrador, cuando configura una unidad con
    `decimales`, `cantidadMinima` e `incremento` válidos, entonces la
    configuración persiste por empresa y solo sus unidades activas pueden
    seleccionarse en productos; valores fuera de rango (máx. 3 decimales,
    mínimo/incremento <= 0 o decimales incompatibles) responden 400 y una
    unidad entera con decimales > 0 se rechaza.
  - CA-07: Dadas dos empresas con configuraciones distintas de la misma
    unidad maestra, cuando cada una crea productos, entonces cada una usa su
    propia configuración y no ve las unidades no configuradas de la otra
    (R-12).
- **Diseño:** `docs/decisions/ADR-0009-...md`, `modelo-de-datos.md`
  (Catálogo), `api-rest.md`, `diseno-interfaz.md` (pantalla Unidades y
  formulario de producto).
- **Plan añadido:**
  - [ ] T5. **Enmienda 2026-12-22:** tablas y siembra al arranque de
        unidades maestras, migración `UnidadesMedidaMaestrasYEmpresa`,
        API, pantalla `/unidades`, producto con `unidadMedidaId` y pruebas
        (CA-01…CA-07).

## Plan de ejecución

- [x] 0. Puerta: spec-002 aprobada (empresa existente).
- [x] T1. Modelo `productos`/`lotes` + migración `CatalogoProductosYLotes`
      (aplicada en la Neon de desarrollo). Verificación: unicidades en BD.
- [x] T2. CRUD, búsqueda y guardas de baja lógica. Verificación: CA-01…
      CA-05 (pruebas unitarias `CatalogoServiceTests` e integración
      `CatalogoIntegracionTests` en verde).
- [x] T3. Frontend: tabla, drawer de producto, sección de lotes en el
      detalle (`ProductosPage`, `LotesDrawer`) y `BuscadorProducto`
      reutilizable. Verificación: `npm run build` en verde.
- [ ] T4. Pruebas de integración (unicidades y búsqueda); commit en `main`.
      Pruebas hechas; commit pendiente de autorización del responsable.
- Riesgos: códigos de barras repetidos entre productos distintos (se
  permite: no es único por diseño, solo es un dato de búsqueda).
