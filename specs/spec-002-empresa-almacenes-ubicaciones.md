# Spec 002: Empresa, almacenes, zonas y ubicaciones

- Estado: Aprobada
- Fecha: 2026-12-17 (aprobada 2026-12-18)

## Contexto y problema

La operación es multi-almacén (ADR-0003), pero el sistema aún no tiene
estructura física: sin almacenes no hay dónde preparar pedidos ni guardar
stock. La spec-001 ya entrega usuarios con empresa resuelta; falta el
catálogo de estructura de esa empresa.

## Objetivo comprobable

El Administrador puede dejar operativa la estructura de su empresa sin
tocar código: al menos 2 almacenes con sus zonas y ubicaciones creados,
con su ubicación `GENERAL` sembrada, listos para usarlos en Inventario
(spec-006) y Pedidos (spec-004).

## Alcance y «no tocar»

- Incluye:
  - Consulta de la empresa actual y estructura disponible para su rol.
  - CRUD de almacenes (código, nombre, dirección, activo).
  - CRUD de zonas por almacén y de ubicaciones por zona.
  - Al crear un almacén: siembra transaccional de zona `General` +
    ubicación `GENERAL` (ver modelo-de-datos.md).
  - Árbol empresa → almacén → zona → ubicación para elegir dónde guardar
    stock y desde dónde sale un pedido.
- No incluye:
  - Gestión multi-empresa (alta de nuevas empresas, SuperAdmin): Fase 3.
  - Asignar almacenes permitidos por usuario (en Fase 1 el personal ve
    todos los de su empresa).
  - Transferencias de stock entre almacenes (Fase 3).
  - Mapa gráfico del almacén (la estructura es una lista/árbol).
- No tocar:
  - Claims ni emisión de tokens de la spec-001.
  - Filtro por empresa (R-12): solo se ven datos de la empresa del token.

## Reglas y contratos

- R-12: toda consulta se acota a la empresa del usuario.
- Unicidades: `(empresa_id, código)` en almacenes; `(almacen_id, nombre)`
  en zonas; `(zona_id, código)` en ubicaciones. Choque → 409.
- Baja lógica: almacenes/zonas/ubicaciones se **desactivan** (`activo`),
  no se borran si tienen referencias (pedidos, stock, movimientos).
  Desactivar/reactivar va por el `PUT` del recurso con `activo: false/true`
  (sin endpoint de borrado).
- Un almacén con pedidos no cerrados (distintos de Entregado/Cancelado)
  no puede desactivarse → 409 con el motivo. En esta spec aún no existe
  el módulo Pedidos: la guarda consulta la interfaz
  `IReferenciasAlmacen` (implementación vacía por ahora); la spec-004 la
  conectará a `pedidos` y la spec-006 a existencias/movimientos.
- Códigos de almacén y de ubicación se normalizan (`trim` + mayúsculas)
  antes de validar unicidad; el nombre de zona se recorta y su unicidad
  se valida sin distinguir mayúsculas. Datos vacíos → 400.
- Contratos (`api-rest.md`):
  - `GET /api/v1/empresa/actual` — empresa del token.
  - `GET /api/v1/estructura` — árbol empresa → almacenes → zonas →
    ubicaciones (con `activo` de cada nodo), para la pantalla y el
    selector de la topbar.
  - `GET /api/v1/almacenes` (paginado, `search`), `GET /{id}`,
    `POST` (201, siembra `General`/`GENERAL`), `PUT /{id}`.
  - `POST /api/v1/almacenes/{id}/zonas`, `GET` equivalente;
    `PUT /api/v1/zonas/{id}`.
  - `POST /api/v1/zonas/{id}/ubicaciones`, `GET` equivalente;
    `PUT /api/v1/ubicaciones/{id}`.
  Permiso: escritura solo Administrador; lectura, roles internos
  (Administrador, Supervisor, Operario). Todo acotado a R-12: un id de
  otra empresa responde 404 sin revelar su existencia.

## Escenarios / criterios de aceptación

- CA-01: Dado el Administrador, cuando crea un almacén, entonces queda
  creado con su zona `General` y ubicación `GENERAL`, sin pasos extra.
- CA-02: Dado un código de almacén duplicado en la misma empresa, cuando
  intenta crearlo, entonces recibe 409 y no se crea nada.
- CA-03: Dado un almacén con pedidos abiertos, cuando intenta
  desactivarlo, entonces recibe 409 indicando los pedidos abiertos.
  (La guarda queda implementada contra `IReferenciasAlmacen`; la
  verificación contra pedidos reales llega con la spec-004.)
- CA-04: Dado un Operario, cuando consulta la estructura, entonces la ve
  (solo lectura) y no puede crear/editar (403 al intentarlo).
- CA-05: Dados dos empresas en datos (semilla futura), cuando un usuario
  de la empresa A lista almacenes, entonces solo ve los de A (R-12).

## Diseño de la solución

Ref.: `modulos.md` (§2), `modelo-de-datos.md` (Almacén),
`api-rest.md`, `diseno-interfaz.md` (pantalla Almacenes).

- Backend: servicios del módulo Almacén en transacción única por alta de
  almacén (almacén + zona + ubicación `GENERAL`).
- Frontend: pantalla Almacenes con árbol a la izquierda y detalle a la
  derecha; altas/ediciones rápidas en **drawer lateral**; desactivar
  confirma con alerta centrada tipo SweetAlert.
- El selector de almacén de la topbar (contexto de trabajo) consume esta
  estructura; su persistencia es preferencia local de UI.

## Plan de ejecución

- [x] 0. Puerta: spec-001 aprobada y spec-002 aprobada por el responsable
      (2026-12-18).
- [x] T1. Modelo `almacenes/zonas/ubicaciones` (`empresas` ya venía de
      spec-001) + migración `AlmacenesSpec002` **aplicada en Neon**
      (2026-12-18, user-secrets locales). Verificado: tablas, índices
      únicos y FK `Restrict` según modelo-de-datos.md.
- [x] T2. Servicios CRUD + siembra de `GENERAL` + guardas de unicidad y
      desactivación (CA-03 contra `IReferenciasAlmacen`, vacía hasta
      spec-004). Verificado con tests de servicio: CA-01…CA-03 y CA-05.
- [x] T3. Frontend: pantalla árbol + detalle, drawers, alerta de
      desactivación y selector de almacén en la topbar. Build verde.
      Verificación en navegador de CA-04 pendiente del responsable
      (igual que CA-01…CA-10 de la spec-001).
- [ ] T4. Pruebas: ✅ 8 de servicio (CA-01/02/03/05, aislamiento R-12) y
      humo contra Neon (`/health` 200, `/estructura` sin token 401,
      OpenAPI con las 8 rutas nuevas); ❌ falta la verificación en
      navegador de CA-01…CA-05 con dos roles y el commit en `main`
      (pendiente de autorización, junto con el de la spec-001).
- Riesgos: desactivar algo referenciado por stock aún no existente en esta
  fase queda cubierto por la misma guarda al llegar la spec-006.
