# Contrato API REST — BovedaWMS

Convenciones comunes a todos los módulos. Cada spec detalla los endpoints
de su funcionalidad; ningún endpoint se aparta de aquí sin actualizar este
documento (y su ADR si aplica).

## Base y formato

- Base: `/api/v1`. JSON con nombres en `camelCase`.
- Identificadores: `uuid` (UUID v7, PK de la tabla y único id público; nunca
  se expone un entero). Fechas: ISO 8601 en UTC (`2026-12-17T10:30:00Z`).
- Éxito: `200` (lectura/acción), `201` con `Location` (creación), `204`
  (sin cuerpo). Errores con `application/problem+json` (ver infra).

## Documentación interactiva (OpenAPI + Scalar)

Generada automáticamente desde los controllers/DTOs (OpenAPI nativo de
.NET 10, paquete `Microsoft.AspNetCore.OpenApi`) y visible **solo en
`Development`**:

- `GET /openapi/v1.json` — contrato crudo.
- `GET /scalar/v1` — UI Scalar para explorar y probar endpoints (con el
  esquema de cookie `boveda_sesion` precargado: se pega el JWT de
  `/auth/login`).
- Las descripciones salen de los comentarios XML `<summary>` +
  `[ProducesResponseType]` de cada controller; esquema `CookieSesion` (cookie
  `boveda_sesion`) aplicado a todo endpoint con `[Authorize]`, no a los
  anónimos ni `/health`.
- En producción no se mapea ningún endpoint de documentación.

Este documento sigue siendo el contrato acordado (errores, paginación,
reglas); el OpenAPI es la referencia viva generada desde el código.

## Autenticación y autorización

- Cookie `HttpOnly` `boveda_sesion` con el JWT (1 h) en todo endpoint
  protegido (ADR-0007; el frontend nunca maneja el token). No existe
  `Authorization: Bearer` ni `POST /auth/refresh`.
- Cada respuesta autenticada emite una cookie nueva (rotación del `jti`) y la
  cabecera `X-Sesion-Expira-En` (ISO 8601 UTC) con la fecha en que la sesión
  caducará si no hay más actividad. `login`, `google`, `register` y
  `GET /auth/me` devuelven `{ expiraEn, usuario }`.
- Claims usados: `sub` (usuario), roles, `empresaId` (ausente mientras la
  cuenta no ha registrado su empresa; ADR-0006), `sid` (sesión) y `jti`
  (token emitido).
- Sin sesión válida o con la sesión revocada/caducada por inactividad →
  `401` (`SESION_INVALIDA` / `SESION_EXPIRADA`) y la cookie se borra. Con
  sesión pero sin permiso → `403` (R-08/R-12). Cuenta sin empresa en un
  endpoint interno → `403` con `code: EMPRESA_PENDIENTE`.
- La respuesta de sesión incluye `usuario.empresaPendiente` y
  `usuario.empresaId` nullable.
- **CSRF:** toda petición `POST`, `PUT`, `PATCH` o `DELETE` con cabecera
  `Origin` debe venir de un origen permitido (`Cors:Origenes`; por defecto
  `http://localhost:5173` y `http://127.0.0.1:5173`) o del propio host; si no
  → `403 CSRF_ORIGEN_INVALIDO`. Los clientes sin navegador que no envían
  `Origin` no se bloquean.
- Inactividad: `empresas.minutos_inactividad_sesion` (por defecto 60, rango
  5–1440), configurable por el Administrador.

### Endpoints de autenticación (detalle en spec-001)

| Método y ruta | Descripción |
| --- | --- |
| `POST /api/v1/auth/register` | Bootstrap del primer Administrador (solo si no hay usuarios; 409 después) → `{expiraEn, usuario}` + cookie de sesión |
| `POST /api/v1/auth/login` | `{email, password}` → `{expiraEn, usuario}` + cookie `boveda_sesion` |
| `POST /api/v1/auth/google` | `{idToken}` de Google Identity Services → valida, vincula por correo verificado y emite sesión igual que login |
| `POST /api/v1/auth/logout` | Revoca la sesión actual y borra la cookie (204); no afecta a Google ni a otros dispositivos |
| `POST /api/v1/auth/logout-all` | Revoca todas las sesiones de BovedaWMS del usuario y borra la cookie (204); no cierra la sesión de Google |
| `GET /api/v1/auth/me` | `{expiraEn, usuario}` actual (rol y empresa) y renueva la sesión |

### Endpoints de almacén (detalle en spec-002)

Lectura: roles internos (Administrador, Supervisor, Operario).
Escritura: solo Administrador. Todo acotado a la empresa del token (R-12);
id de otra empresa → 404. Desactivar = `PUT` con `activo: false` (baja
lógica); choque de unicidad → 409 (`ALMACEN_CODIGO_DUPLICADO`,
`ZONA_NOMBRE_DUPLICADO`, `UBICACION_CODIGO_DUPLICADO`).

| Método y ruta | Descripción |
| --- | --- |
| `POST /api/v1/empresa` | Onboarding: crea la empresa del Administrador sin empresa (201; 409 si ya tiene) y reemite el JWT con `empresaId` |
| `GET /api/v1/empresa/actual` | Empresa del usuario autenticado (razón social, RUC, dirección, contacto y `minutosInactividadSesion`) |
| `PUT /api/v1/empresa/actual/sesion` | Configura `minutosInactividadSesion` (5–1440; solo Administrador; 400 `SESION_MINUTOS_INVALIDOS`) |
| `GET /api/v1/estructura` | Árbol empresa → almacenes → zonas / áreas → puntos de almacenaje (con `activo`) |
| `GET /api/v1/almacenes` | Lista paginada (`search`, `page`, `pageSize`) |
| `GET /api/v1/almacenes/{id}` | Detalle de un almacén |
| `POST /api/v1/almacenes` | Crea el almacén con `direccion` obligatoria, sin siembra de zonas/puntos (201) |
| `PUT /api/v1/almacenes/{id}` | Edita; `activo: false` desactiva (409 si tiene pedidos abiertos) |
| `POST /api/v1/almacenes/{id}/zonas` | Crea una zona / área (201) |
| `GET /api/v1/almacenes/{id}/zonas` | Zonas / áreas del almacén |
| `PUT /api/v1/zonas/{id}` | Edita una zona / área (nombre y/o `activo`) |
| `POST /api/v1/zonas/{id}/ubicaciones` | Crea un punto de almacenaje (201) |
| `GET /api/v1/zonas/{id}/ubicaciones` | Puntos de almacenaje de la zona / área |
| `PUT /api/v1/ubicaciones/{id}` | Edita un punto de almacenaje (código y/o `activo`) |

`direccion` del almacén es obligatoria (máx. 300); vacía → 400
`DATOS_INVALIDOS`. Las rutas y códigos de error (`UBICACION_CODIGO_DUPLICADO`)
se mantienen estables; «ubicación» en la API/tabla equivale al «punto de
almacenaje» visible. La dirección de la empresa y la de cada almacén son
independientes.

### Endpoints de catálogo (detalle en spec-003)

Lectura: roles internos (Administrador, Supervisor, Operario).
Escritura: solo Administrador. Todo acotado a la empresa del token (R-12);
id de otra empresa → 404. Desactivar = `PUT` con `activo: false` (baja
lógica; el producto sigue en el listado de administración pero sale de la
búsqueda de formularios). Choque de unicidad → 409 (`SKU_DUPLICADO`,
`LOTE_CODIGO_DUPLICADO`); fechas incoherentes o campos inválidos → 400
`CATALOGO_DATOS_INVALIDOS`. El SKU y el código de lote se normalizan a
mayúsculas; el código de barras es texto buscable (R-10) y no único.

| Método y ruta | Descripción |
| --- | --- |
| `GET /api/v1/productos` | Lista paginada (`search` por nombre/SKU/código de barras, `activo`, `page`, `pageSize`) |
| `GET /api/v1/productos/buscar` | Búsqueda rápida para formularios (`q`, `limite` ≤ 50, defecto 20): solo productos activos |
| `GET /api/v1/productos/{id}` | Detalle de un producto |
| `POST /api/v1/productos` | Crea un producto (201; `requiereLote` booleano) |
| `PUT /api/v1/productos/{id}` | Edita un producto; `activo: false` lo desactiva |
| `GET /api/v1/productos/{id}/lotes` | Lotes del producto (activos e inactivos) |
| `POST /api/v1/productos/{id}/lotes` | Crea un lote (201; fechas opcionales) |
| `PUT /api/v1/lotes/{id}` | Edita un lote; `activo: false` lo desactiva |

### Endpoints de clientes y pedidos (detalle en spec-004)

Lectura: roles internos (Administrador, Supervisor, Operario). Alta y
edición: Supervisor/Administrador; el Operario solo consulta (403 al
escribir). Todo acotado a la empresa del token (R-12); id de otra empresa →
404. Errores de datos/reglas → 400 `PEDIDOS_DATOS_INVALIDOS`; editar un
pedido que no está en `Registrado` → 409 `PEDIDO_NO_EDITABLE`.

- Cliente: `tipo` (`persona`/`empresa`) y `nombre` obligatorios; `email`,
  `telefono` y `direccion` opcionales.
- Pedido: `almacenId` activo de la empresa, `direccionEntrega` obligatoria,
  ventana opcional (`fin ≥ inicio`), `notas` opcionales y ≥1 línea con
  producto activo y cantidad > 0. Si se repite un producto, el servidor
  agrupa y suma cantidades.
- Número visible generado en servidor: `PED-AAAA-NNNN` (reinicia cada año
  natural), único por empresa; el alta crea pedido + líneas + evento
  inicial de trazabilidad en una transacción.

| Método y ruta | Descripción |
| --- | --- |
| `GET /api/v1/clientes` | Lista paginada (`search` por nombre/email/teléfono, `page`, `pageSize`) |
| `POST /api/v1/clientes` | Crea un cliente (201) |
| `PUT /api/v1/clientes/{id}` | Edita un cliente |
| `GET /api/v1/pedidos` | Lista paginada (`estado`, `almacenId`, `clienteId`, `search` por número/cliente/dirección, `page`, `pageSize`) |
| `GET /api/v1/pedidos/{id}` | Detalle con líneas |
| `POST /api/v1/pedidos` | Crea un pedido manual en `Registrado` (201) con evento inicial |
| `PUT /api/v1/pedidos/{id}` | Edita el pedido solo si está `Registrado` (reemplaza líneas) |

## Errores (ProblemDetails)

```json
{
  "title": "Transición de estado no permitida",
  "status": 409,
  "detail": "Un pedido en «Entregado» no puede pasar a «En preparación».",
  "code": "PEDIDO_TRANSICION_INVALIDA",
  "traceId": "00-…"
}
```

| Caso | HTTP |
| --- | --- |
| Validación de entrada | `400` con `errors` por campo |
| Sin autenticación / sesión caducada | `401` |
| Sin permiso (rol o empresa) o empresa pendiente de onboarding | `403` |
| Recurso no encontrado (o de otra empresa: 404, no revelar existencia) | `404` |
| Conflicto de regla de negocio o de unicidad (SKU/email duplicado) | `409` |

## Listados

- Parámetros: `page` (desde 1), `pageSize` (defecto 20, máximo 100),
  `search` cuando aplique, y filtros propios documentados por spec
  (p. ej. `estado`, `almacenId`, `clienteId`).
- Respuesta uniforme:

```json
{ "items": [ … ], "total": 42, "page": 1, "pageSize": 20 }
```

Orden por defecto estable: `creado_en` descendente salvo que la spec diga
otra cosa.

## Convenciones por recurso

- Cambios de estado de pedido: **nunca** `PATCH` directo sobre `estado`.
  Se usa una acción explícita:

  ```http
  POST /api/v1/pedidos/{id}/transiciones
  { "estadoNuevo": "EnPreparacion", "nota": "…" }
  ```

  que valida la tabla de transiciones (R-09), aplica la regla y registra
  el evento de trazabilidad en la misma transacción (R-01).

- Inventario: el stock solo cambia creando movimientos
  (`POST /api/v1/inventario/movimientos`, R-06).
- Altas con unicidad (SKU, correo, código de almacén) responden `409` si
  chocan, no `500`.
- Sin versionado distinto de `/v1` por ahora; un cambio incompatible de
  contrato crea `/v2` y se registra en ADR.

## Enmienda 2026-12-22 — Taxonomía, unidades de medida y pedidos

### Taxonomía (detalle en `docs/architecture/taxonomia.md`, spec-002)

Escritura solo Administrador; lectura roles internos; acotado a la empresa
del token (R-12); id de otra empresa → 404. Errores estables:
`TAXONOMIA_ZONA_DUPLICADA`, `TAXONOMIA_PUNTO_DUPLICADO` y
`TAXONOMIA_PUNTO_EN_USO` (409), `UBICACION_PUNTO_FUERA_DE_ZONA` (400),
`ZONA_TAXONOMIA_DUPLICADA` y `UBICACION_TAXONOMIA_DUPLICADA` (409).

| Método y ruta | Descripción |
| --- | --- |
| `GET /api/v1/taxonomia` | Catálogo de la empresa: zonas (con sus puntos asignados) y todos los puntos |
| `POST /api/v1/taxonomia/zonas` | Crea zona de taxonomía `{ nombre }` (201) |
| `PUT /api/v1/taxonomia/zonas/{id}` | Edita nombre y/o `activo` |
| `POST /api/v1/taxonomia/puntos` | Crea punto de taxonomía `{ codigo, nombre? }` (201) |
| `PUT /api/v1/taxonomia/puntos/{id}` | Edita código, nombre y/o `activo` |
| `POST /api/v1/taxonomia/zonas/{id}/puntos` | Asigna `{ puntoId }` a la zona (idempotente) |
| `DELETE /api/v1/taxonomia/zonas/{id}/puntos/{puntoId}` | Quita la asignación si no está en uso (409 `TAXONOMIA_PUNTO_EN_USO`) |

Cambios en estructura física: `POST /api/v1/almacenes/{id}/zonas` recibe
`{ taxonomiaZonaId }`; `POST /api/v1/zonas/{id}/ubicaciones` recibe
`{ taxonomiaPuntoId }`; los `PUT` admiten cambiar la referencia y
`activo`. El nombre de la zona y el código del punto visibles salen de la
taxonomía.

### Unidades de medida (detalle en ADR-0009, specs 003 y 009)

| Método y ruta | Descripción |
| --- | --- |
| `GET /api/v1/unidades-medida/maestras` | Catálogo maestro global (Administrador, también sin empresa) para onboarding y pantalla `/unidades` |
| `GET /api/v1/unidades-medida` | Unidades configuradas por la empresa del token (roles internos) |
| `PUT /api/v1/unidades-medida/{unidadMedidaId}` | Upsert de la configuración de la empresa: `decimales`, `cantidadMinima`, `incremento`, `activo` (solo Administrador) |

- Combina maestro + configuración de la empresa. Errores: 400
  `UNIDAD_DATOS_INVALIDOS` (decimales fuera de 0–3, entera con decimales,
  mínimo/incremento <= 0 o con más decimales que los configurados); 409
  `UNIDAD_EN_USO` (desactivar una unidad usada por productos activos).
- `POST /api/v1/empresa` exige `unidadesMedida` no vacío con
  `{ unidadMedidaId, decimales, cantidadMinima, incremento }`; lista vacía,
  repetida, inválida o unidad inexistente → 400 `EMPRESA_DATOS_INVALIDOS`.
- Productos: alta/edición usan `unidadMedidaId` (sin texto libre); el DTO
  expone `unidadMedidaId`, `unidadMedida` (código), `unidadMedidaNombre`,
  `decimales`, `cantidadMinima` e `incremento`.

### Pedidos (enmienda 2026-12-22 de spec-004)

- `ventanaEntregaInicio` / `ventanaEntregaFin` son fechas sin hora
  (`YYYY-MM-DD` o `null`); si ambas existen `fin >= inicio` (400
  `PEDIDOS_DATOS_INVALIDOS`).
- R-04 ampliada: cada línea valida cantidad ≥ `cantidadMinima`, múltiplo de
  `incremento` y máximo `decimales` de la unidad del producto en la empresa
  (al agrupar se valida cada línea y el total); incumplimiento → 400
  `PEDIDOS_DATOS_INVALIDOS` con el motivo.
- `PedidoLineaDto` expone `unidadMedidaId`, `unidadMedida` (código),
  `unidadMedidaNombre`, `decimales`, `cantidadMinima` e `incremento`.
