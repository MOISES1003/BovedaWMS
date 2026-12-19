# Modelo de datos (schema físico propuesto) — BovedaWMS

Propuesta a nivel de tablas para PostgreSQL (Neon) con EF Core. El detalle
fino de cada tabla se cierra en la spec del módulo correspondiente; hay
migraciones desde la spec-001 (`InicialSpec001`, `AlmacenesSpec002`).
Este documento fija nombres, relaciones y restricciones para que las
specs no improvisen.

## Convenciones

- Tablas en `snake_case` plural en español (`pedidos`, `pedido_lineas`).
- PK `id` tipo `uuid` en todas las tablas.
- Toda tabla operativa lleva `empresa_id` (excepto `empresas`) y se filtra
  por él en cada consulta (R-12, ADR-0003).
- Auditoría mínima: `creado_en timestamptz`, `actualizado_en timestamptz`;
  y `creado_por` donde aplica registrar al actor.
- Baja lógica con `activo boolean` en catálogos y estructura (empresas,
  almacenes, ubicaciones, productos, usuarios): no se borra lo que otros
  datos referencian. Los pedidos nunca se borran: se cancelan (R-09).
- Estados como `varchar` con `CHECK` de valores permitidos (simple en EF y
  en SQL), no enums nativos de PostgreSQL.
- Cantidades: `numeric(18,3)` con `CHECK cantidad >= 0` en existencias.

## Tablas por módulo

### Identidad

| Tabla | Campos clave | Notas |
| --- | --- | --- |
| `usuarios` | email único normalizado, `nombre_completo`, `empresa_id` FK, `activo`, `cliente_id` FK nullable único, `transportista_id` FK nullable único | Extiende las columnas estándar de Identity (hash, etc.) |
| `roles` / `usuarios_roles` | nombre, `empresa_id` | Tablas estándar de Identity renombradas; roles iniciales de usuarios-y-roles.md |
| `usuario_logins` | login de Google (proveedor + clave) | Vincula la cuenta Google a la misma fila de usuario (ADR-0002) |
| `sesiones_refresco` | `usuario_id`, `token_hash` único, `expira_en`, `revocado_en`, `reemplazado_por_id` FK nullable | Guardar solo el hash del refresh token; rotación al renovar |

### Almacén

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `empresas` | nombre, `activo` | — |
| `almacenes` | `empresa_id`, nombre, código, dirección, `activo` | (empresa_id, código) |
| `zonas` | `almacen_id`, nombre, `activo` | (almacen_id, nombre) |
| `ubicaciones` | `zona_id`, código (p. ej. `A1-P2-N3`), `activo` | (zona_id, código) |

Al crear un almacén se crea una ubicación `GENERAL` en una zona `General`:
todo el stock reside siempre en una ubicación (simplifica Inventario).

### Catálogo y clientes

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `clientes` | `empresa_id`, tipo (`persona`/`empresa`), nombre, email, teléfono, dirección | — |
| `productos` | `empresa_id`, SKU, nombre, descripción, unidad_medida, `codigo_barras` nullable, `requiere_lote bool`, `activo` | (empresa_id, sku) |
| `lotes` | `empresa_id`, `producto_id`, código, `fecha_vencimiento` nullable, `activo` | (empresa_id, producto_id, código) |

### Inventario

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `inventarios` | `empresa_id`, `producto_id`, `almacen_id`, `ubicacion_id` (NOT NULL), `lote_id` nullable, `cantidad numeric(18,3)` | Único por (empresa, producto, almacén, ubicación[, lote]) con índices únicos parciales para el caso `lote_id IS NULL` |
| `movimientos_inventario` | `empresa_id`, tipo (`entrada`/`salida`/`ajuste`), `producto_id`, `almacen_id`, `ubicacion_id`, `lote_id` nullable, cantidad con signo, motivo, `pedido_id` nullable, `usuario_id` | — (libroappend-only: no se edita) |

### Pedidos y trazabilidad

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `pedidos` | `empresa_id`, `almacen_id` (origen), `cliente_id`, `numero` visible, `estado` (CHECK), dirección de entrega, `ventana_entrega_inicio/fin` nullable, notas, `motivo_cancelacion` nullable, `creado_por` | (empresa_id, numero) |
| `pedido_lineas` | `pedido_id`, `producto_id`, `cantidad > 0` | Al menos una línea por pedido (R-04) |
| `eventos_trazabilidad` | `empresa_id`, `pedido_id`, `estado_anterior` nullable, `estado_nuevo`, `usuario_id`, `actor_rol`, nota nullable, `creado_en` | Append-only (R-01); sin `actualizado_en` |
| `incidencias` | `empresa_id`, `pedido_id`, `tipo`, descripción, `estado` (`abierta`/`resuelta`/`cerrada`), `resolucion` nullable, `creada_por` | — |

### Transporte (Fase 2)

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `transportistas` | `empresa_id`, tipo (`persona`/`empresa`), nombre, email, teléfono, `vehiculo_placa`/`vehiculo_tipo` nullable, `activo` | — |
| `asignaciones_transporte` | `empresa_id`, `pedido_id`, `transportista_id`, `estado` (asignado/recogido/en_ruta/entregado/cancelado), `recogida_programada_inicio/fin`, `entrega_programada_inicio/fin`, `recogido_en`, `entregado_en`, notas | Un pedido solo puede tener una asignación vigente |

## Relaciones (resumen)

```text
empresas 1─N almacenes 1─N zonas 1─N ubicaciones
empresas 1─N usuarios / clientes / transportistas / productos / pedidos
productos 1─N lotes
inventarios N─1 producto, almacen, ubicacion, lote?
pedidos 1─N pedido_lineas;  1─N eventos_trazabilidad; 1─N incidencias
pedidos 1─1 asignacion_transporte vigente;  N─1 transportista
usuarios N─0..1 cliente;  N─0..1 transportista (cuenta vinculada, Fase 2)
```

## Pendiente por spec

- Formato exacto del `numero` de pedido (se define en spec-004).
- Índices secundarios por patrones de consulta (filtros de listados).
- Si `pedidos` guarda snapshots (nombre/dirección del cliente al momento
  del pedido) para preservar historia ante cambios del catálogo de clientes.
