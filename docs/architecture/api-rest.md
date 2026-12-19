# Contrato API REST — BovedaWMS

Convenciones comunes a todos los módulos. Cada spec detalla los endpoints
de su funcionalidad; ningún endpoint se aparta de aquí sin actualizar este
documento (y su ADR si aplica).

## Base y formato

- Base: `/api/v1`. JSON con nombres en `camelCase`.
- Identificadores: `uuid`. Fechas: ISO 8601 en UTC (`2026-12-17T10:30:00Z`).
- Éxito: `200` (lectura/acción), `201` con `Location` (creación), `204`
  (sin cuerpo). Errores con `application/problem+json` (ver infra).

## Documentación interactiva (OpenAPI + Scalar)

Generada automáticamente desde los controllers/DTOs (OpenAPI nativo de
.NET 10, paquete `Microsoft.AspNetCore.OpenApi`) y visible **solo en
`Development`**:

- `GET /openapi/v1.json` — contrato crudo.
- `GET /scalar/v1` — UI Scalar para explorar y probar endpoints (con el
  esquema Bearer precargado: se pega el JWT de `/auth/login`).
- Las descripciones salen de los comentarios XML `<summary>` +
  `[ProducesResponseType]` de cada controller; schema `Bearer` (JWT)
  aplicado a todo endpoint con `[Authorize]`, no a los anónimos ni `/health`.
- En producción no se mapea ningún endpoint de documentación.

Este documento sigue siendo el contrato acordado (errores, paginación,
reglas); el OpenAPI es la referencia viva generada desde el código.

## Autenticación y autorización

- `Authorization: Bearer <JWT>` en todo endpoint protegido (ADR-0002).
- Claims usados: `sub` (usuario), roles, `empresaId`.
- Sin token válido → `401`. Con token pero sin permiso → `403` (R-08/R-12).

### Endpoints de autenticación (detalle en spec-001)

| Método y ruta | Descripción |
| --- | --- |
| `POST /api/v1/auth/login` | `{email, password}` → `{accessToken, usuario}` + cookie de refresh |
| `POST /api/v1/auth/google` | `{idToken}` de Google Identity Services → valida, vincula por correo verificado y emite sesión igual que login |
| `POST /api/v1/auth/refresh` | Cookie de refresh → nuevo access token (rota el refresh) |
| `POST /api/v1/auth/logout` | Revoca el refresh token de la cookie |
| `GET /api/v1/auth/me` | Usuario actual (rol, empresa) para hidratar el frontend |

### Endpoints de almacén (detalle en spec-002)

Lectura: roles internos (Administrador, Supervisor, Operario).
Escritura: solo Administrador. Todo acotado a la empresa del token (R-12);
id de otra empresa → 404. Desactivar = `PUT` con `activo: false` (baja
lógica); choque de unicidad → 409 (`ALMACEN_CODIGO_DUPLICADO`,
`ZONA_NOMBRE_DUPLICADO`, `UBICACION_CODIGO_DUPLICADO`).

| Método y ruta | Descripción |
| --- | --- |
| `GET /api/v1/empresa/actual` | Empresa del usuario autenticado |
| `GET /api/v1/estructura` | Árbol empresa → almacenes → zonas → ubicaciones (con `activo`) |
| `GET /api/v1/almacenes` | Lista paginada (`search`, `page`, `pageSize`) |
| `GET /api/v1/almacenes/{id}` | Detalle de un almacén |
| `POST /api/v1/almacenes` | Crea el almacén y siembra zona «General» + ubicación «GENERAL» (201) |
| `PUT /api/v1/almacenes/{id}` | Edita; `activo: false` desactiva (409 si tiene pedidos abiertos) |
| `POST /api/v1/almacenes/{id}/zonas` | Crea una zona (201) |
| `GET /api/v1/almacenes/{id}/zonas` | Zonas del almacén |
| `PUT /api/v1/zonas/{id}` | Edita una zona (nombre y/o `activo`) |
| `POST /api/v1/zonas/{id}/ubicaciones` | Crea una ubicación (201) |
| `GET /api/v1/zonas/{id}/ubicaciones` | Ubicaciones de la zona |
| `PUT /api/v1/ubicaciones/{id}` | Edita una ubicación (código y/o `activo`) |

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
| Sin permiso (rol o empresa) | `403` |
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
