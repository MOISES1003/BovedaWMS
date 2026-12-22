# Spec 002: Empresa, almacenes, zonas y ubicaciones

- Estado: Aprobada
- Fecha: 2026-12-17 (aprobada 2026-12-18; enmienda 2026-12-20: empresa
  configurable sin semilla, ADR-0006; enmienda 2026-12-21: dirección
  obligatoria del almacén, sin siembra `General`/`GENERAL`, vocabulario
  «zona / área» y «punto de almacenaje»; enmienda 2026-12-22: taxonomía de
  zonas y puntos por empresa, sin texto libre en Almacenes, ADR-0008 y
  ADR-0009)

## Contexto y problema

La operación es multi-almacén (ADR-0003), pero el sistema aún no tiene
estructura física: sin almacenes no hay dónde preparar pedidos ni guardar
stock. La spec-001 entrega usuarios y el primer Administrador nace sin
empresa; falta el alta de la empresa en el onboarding y el catálogo de
estructura de esa empresa.

## Objetivo comprobable

El Administrador puede dejar operativa la estructura de su empresa sin
tocar código: al menos 2 almacenes con su dirección física obligatoria y
las zonas / áreas y puntos de almacenaje que él mismo cree (sin siembra
automática), listos para usarlos en Inventario (spec-006) y Pedidos
(spec-004).

## Alcance y «no tocar»

- Incluye:
  - Alta de la empresa del Administrador en el onboarding
    (`POST /api/v1/empresa`): razón social, RUC, dirección y teléfono/email
    opcionales. Sin empresa sembrada. Detalle propio en la spec-009.
  - Consulta de la empresa actual y estructura disponible para su rol.
  - CRUD de almacenes (código, nombre, dirección obligatoria, activo). Cada
    almacén es una sede física con dirección propia; no hereda la de la
    empresa.
  - CRUD de zonas / áreas por almacén y de puntos de almacenaje (tabla
    `ubicaciones`) por zona / área.
  - Sin siembra automática: al crear un almacén no se crean zonas ni
    puntos de almacenaje; el Administrador los gestiona como catálogo
    cuando los necesite.
  - Árbol empresa → almacén → zona / área → punto de almacenaje para elegir
    dónde guardar stock y desde dónde sale un pedido.
- No incluye:
  - Edición/configuración de los datos de la empresa tras el onboarding
    (`PUT` de empresa): spec futura.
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
- Empresa (ADR-0006): razón social, RUC de exactamente 11 dígitos único
  entre empresas, dirección obligatoria y teléfono/email opcionales. El
  alta solo la hace un Administrador sin empresa; si ya tiene empresa → 409
  (`EMPRESA_YA_REGISTRADA`); RUC inválido → 400
  (`EMPRESA_DATOS_INVALIDOS`); RUC repetido → 409 (`RUC_DUPLICADO`).
- Unicidades: `(empresa_id, código)` en almacenes; `(almacen_id, nombre)`
  en zonas / áreas; `(zona_id, código)` en puntos de almacenaje (tabla
  `ubicaciones`). Choque → 409.
- La dirección del almacén es texto libre obligatoria (máx. 300
  caracteres, p. ej. jirón/avenida/urbanización); vacía → 400
  (`DATOS_INVALIDOS`). La dirección de la empresa y la de cada almacén son
  independientes.
- Baja lógica: almacenes, zonas / áreas y puntos de almacenaje se
  **desactivan** (`activo`), no se borran si tienen referencias (pedidos,
  stock, movimientos).
  Desactivar/reactivar va por el `PUT` del recurso con `activo: false/true`
  (sin endpoint de borrado).
- Un almacén con pedidos no cerrados (distintos de Entregado/Cancelado)
  no puede desactivarse → 409 con el motivo. En esta spec aún no existe
  el módulo Pedidos: la guarda consulta la interfaz
  `IReferenciasAlmacen` (implementación vacía por ahora); la spec-004 la
  conectará a `pedidos` y la spec-006 a existencias/movimientos.
- Códigos de almacén y de punto de almacenaje se normalizan (`trim` +
  mayúsculas) antes de validar unicidad; el nombre de zona / área se
  recorta y su unicidad se valida sin distinguir mayúsculas. Datos vacíos
  → 400.
- Contratos (`api-rest.md`):
  - `POST /api/v1/empresa` — onboarding: crea la empresa del Administrador
    autenticado sin empresa (201; devuelve el usuario actualizado; la
    sesión se renueva para incluir `empresaId`).
  - `GET /api/v1/empresa/actual` — empresa del token (razón social, RUC,
    dirección, teléfono, email, activo).
  - `GET /api/v1/estructura` — árbol empresa → almacenes → zonas / áreas
    → puntos de almacenaje (con `activo` de cada nodo), para la pantalla y
    el selector de la topbar.
  - `GET /api/v1/almacenes` (paginado, `search`), `GET /{id}`,
    `POST` (201; exige `direccion`, sin siembra), `PUT /{id}`.
  - `POST /api/v1/almacenes/{id}/zonas`, `GET` equivalente;
    `PUT /api/v1/zonas/{id}`.
  - `POST /api/v1/zonas/{id}/ubicaciones` (punto de almacenaje), `GET`
    equivalente; `PUT /api/v1/ubicaciones/{id}` (rutas y códigos de error
    estables; «ubicación» en API/tabla = punto de almacenaje).
  Permiso: escritura solo Administrador; lectura, roles internos
  (Administrador, Supervisor, Operario). Todo acotado a R-12: un id de
  otra empresa responde 404 sin revelar su existencia.

## Escenarios / criterios de aceptación

- CA-01: Dado el Administrador, cuando crea un almacén con código, nombre
  y dirección obligatoria, entonces queda creado activo con su dirección
  propia y sin zonas ni puntos de almacenaje automáticos (sin
  `General`/`GENERAL`).
- CA-02: Dado un código de almacén duplicado en la misma empresa, cuando
  intenta crearlo, entonces recibe 409 y no se crea nada.
- CA-03: Dado un almacén con pedidos abiertos, cuando intenta
  desactivarlo, entonces recibe 409 indicando los pedidos abiertos.
  (La guarda queda implementada contra `IReferenciasAlmacen`; la
  verificación contra pedidos reales llega con la spec-004.)
- CA-04: Dado un Operario, cuando consulta la estructura, entonces la ve
  (solo lectura) y no puede crear/editar (403 al intentarlo).
- CA-05: Dadas dos empresas registradas (en datos de prueba; no hay
  semilla), cuando un usuario de la empresa A lista almacenes, entonces
  solo ve los de A (R-12).
- CA-06: Dado un Administrador sin empresa, cuando registra una empresa con
  razón social, RUC de 11 dígitos, dirección y contacto opcional, entonces
  queda creada y asociada a su cuenta; un segundo alta para la misma cuenta
  responde 409.
- CA-07: Dado un RUC ya usado por otra empresa (o con longitud distinta de
  11 dígitos), el alta responde 409 (`RUC_DUPLICADO`) o 400 y no crea la
  empresa.
- CA-08: Dado un Administrador, cuando intenta crear o editar un almacén
  sin dirección, entonces recibe 400 (`DATOS_INVALIDOS`) y no se guarda
  nada.
- CA-09: Dado un almacén sin zonas / áreas, cuando el Administrador crea
  una zona / área y luego un punto de almacenaje, entonces ambos aparecen
  en el árbol y pueden seleccionarse; cada empresa gestiona los suyos y
  otra empresa no los ve (R-12).

## Diseño de la solución

Ref.: `modulos.md` (§2), `modelo-de-datos.md` (Almacén),
`api-rest.md`, `diseno-interfaz.md` (pantalla Almacenes).

- Backend: servicios del módulo Almacén; alta/edición de almacén en una
  sola escritura con `direccion` obligatoria y sin siembra de zonas ni
  puntos de almacenaje. La tabla `ubicaciones` conserva su nombre técnico
  y representa el «punto de almacenaje» visible.
- Frontend: pantalla Almacenes con árbol a la izquierda y detalle a la
  derecha; altas/ediciones rápidas en **drawer lateral**; desactivar
  confirma con alerta centrada tipo SweetAlert. Etiquetas visibles:
  «Dirección del almacén», «Zona / área» y «Punto de almacenaje».
- El selector de almacén de la topbar (contexto de trabajo) consume esta
  estructura; su persistencia es preferencia local de UI.

## Enmienda 2026-12-22 — Taxonomía de zonas y puntos

- **Motivo:** el texto libre en zonas y puntos físicos generaba duplicados
  y no permitía limitar cada almacén a las zonas/puntos autorizados por la
  empresa. El responsable aprueba separar el catálogo lógico (taxonomía) de
  la estructura física y registrarlo en `docs/architecture/taxonomia.md`.
  Aplica ADR-0008 (selects con Downshift) y se apoya en la limpieza total de
  datos de desarrollo autorizada.
- **Reglas/contratos:**
  - Nuevas tablas `taxonomia_zonas`, `taxonomia_puntos` y
    `taxonomia_zona_puntos`: catálogo por empresa; un punto puede
    pertenecer a varias zonas de taxonomía; unicidad de zona por nombre
    (sin distinguir mayúsculas) y de punto por código normalizado a
    mayúsculas; baja lógica con `activo`.
  - Las tablas físicas `zonas` y `ubicaciones` dejan de guardar texto libre:
    `zonas.taxonomia_zona_id` (único por almacén) y
    `ubicaciones.taxonomia_punto_id` (único por zona física). El nombre de
    la zona y el código del punto se muestran desde la taxonomía.
  - Una zona física solo usa una zona de taxonomía activa de su empresa; un
    punto físico solo usa un punto activo de su empresa **asignado a la zona
    de taxonomía de la zona física**; si no → 400
    `UBICACION_PUNTO_FUERA_DE_ZONA`.
  - Endpoints (`api-rest.md`): `GET /api/v1/taxonomia`,
    `POST/PUT /api/v1/taxonomia/zonas`, `POST/PUT /api/v1/taxonomia/puntos`,
    `POST /api/v1/taxonomia/zonas/{id}/puntos` y
    `DELETE /api/v1/taxonomia/zonas/{id}/puntos/{puntoId}` (409
    `TAXONOMIA_PUNTO_EN_USO` si un almacén lo usa en esa zona).
    `POST /api/v1/almacenes/{id}/zonas` recibe `{ taxonomiaZonaId }`;
    `POST /api/v1/zonas/{id}/ubicaciones` recibe `{ taxonomiaPuntoId }`;
    `PUT` de ambos admite cambiar la referencia y `activo`. Escritura solo
    Administrador; lectura roles internos; R-12.
  - Errores nuevos: `TAXONOMIA_ZONA_DUPLICADA`,
    `TAXONOMIA_PUNTO_DUPLICADO`, `ZONA_TAXONOMIA_DUPLICADA`,
    `UBICACION_TAXONOMIA_DUPLICADA` (409).
- **Criterios añadidos:**
  - CA-10: Dado un Administrador, cuando crea zonas y puntos de taxonomía,
    asigna un punto a dos zonas y luego crea una zona física en un almacén,
    entonces solo puede elegir zonas/puntos activos de su empresa y un punto
    asignado a la zona de taxonomía elegida; un punto no asignado responde
    400 y los duplicados 409.
  - CA-11: Dadas dos empresas con su propia taxonomía, cuando un usuario de
    la empresa A consulta/edita, entonces no ve ni puede referenciar la
    taxonomía de B (R-12, 404).
- **Diseño:** `docs/architecture/taxonomia.md`; pantalla `/taxonomia` con
  árbol empresa → zonas → puntos (drawer lateral, SweetAlert para baja y
  quitar relación); pantalla Almacenes usa `SelectAutocomplete` (ADR-0008)
  para elegir zona de taxonomía y punto permitido.
- **Plan añadido:**
  - [ ] T7. **Enmienda 2026-12-22:** tablas de taxonomía, migración
        `TaxonomiaEstructura` (tras limpiar los datos de desarrollo), API,
        pantalla `/taxonomia`, Almacenes sin texto libre, pruebas y docs
        (`taxonomia.md`, `modelo-de-datos.md`, `api-rest.md`,
        `diseno-interfaz.md`, `estructura-frontend.md`).

## Plan de ejecución

- [x] 0. Puerta: spec-001 aprobada y spec-002 aprobada por el responsable
      (2026-12-18).
- [x] T1. Modelo `almacenes/zonas/ubicaciones` (`empresas` ya venía de
      spec-001) + migración `AlmacenesSpec002` **aplicada en Neon**
      (2026-12-18, user-secrets locales). Verificado: tablas, índices
      únicos y FK `Restrict` según modelo-de-datos.md. (Sustituida por la
      migración única `Inicial`, ver T5.)
- [x] T2. Servicios CRUD + siembra de `GENERAL` + guardas de unicidad y
      desactivación (CA-03 contra `IReferenciasAlmacen`, vacía hasta
      spec-004). Verificado con tests de servicio: CA-01…CA-03 y CA-05.
- [x] T3. Frontend: pantalla árbol + detalle, drawers, alerta de
      desactivación y selector de almacén en la topbar. Build verde.
      Verificación en navegador de CA-04 pendiente del responsable
      (igual que CA-01…CA-10 de la spec-001).
- [x] T5. **Enmienda 2026-12-20 (ADR-0006):** `empresas` sin semilla con
      `ruc` (único), `direccion`, `telefono`, `email`; onboarding
      `POST /api/v1/empresa`; `usuarios.empresa_id` nullable; migración
      `Inicial` regenerada y Neon de desarrollo reseteada. Tests de
      integración cubren alta, 403 pendiente, 409 repetida y RUC. La
      edición de empresa queda para spec futura.
- [x] T6. **Enmienda 2026-12-21:** `almacenes.direccion` obligatoria
      (máx. 300, no se hereda de la empresa); `CrearAlmacenAsync` deja de
      sembrar `General`/`GENERAL`; vocabulario visible «Zona / área» y
      «Punto de almacenaje» (tabla `ubicaciones` y rutas estables);
      migración `LimpiezaAlmacenesYDireccionObligatoria` aplicada en Neon
      (limpia `ubicaciones`, `zonas` y `almacenes` de desarrollo y pasa
      `direccion` a NOT NULL). Frontend y pruebas actualizados; selector
      reutilizable de estructura queda para spec-004/spec-006.
- [ ] T4. Pruebas: ✅ 9 de servicio (CA-01/02/03/05/08, aislamiento R-12),
      integración de onboarding y humo contra Neon (`/health` 200,
      `/estructura` sin token 401); ❌ falta la verificación en
      navegador de CA-01…CA-09 con dos roles y el commit en `main`
      (pendiente de autorización, junto con el de la spec-001).
- Riesgos: desactivar algo referenciado por stock aún no existente en esta
  fase queda cubierto por la misma guarda al llegar la spec-006.
