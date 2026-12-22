# Modelo de datos (schema físico propuesto) — BovedaWMS

Propuesta a nivel de tablas para PostgreSQL (Neon) con EF Core. El detalle
fino de cada tabla se cierra en la spec del módulo correspondiente; hay una
migración inicial (`Inicial`, regenerada el 2026-12-20 tras el reset de
desarrollo), y posteriores `SesionDeslizante` (ADR-0007: sustituye
`sesiones_refresco` por `sesiones_usuario`/`sesiones_token` y añade
`empresas.minutos_inactividad_sesion`), `CatalogoProductosYLotes` (spec-003),
`LimpiezaAlmacenesYDireccionObligatoria` (enmienda spec-002) y
`PedidosManualesYTrazabilidad` (spec-004). Enmienda 2026-12-22: se añaden
`TaxonomiaEstructura` (taxonomía de zonas/puntos), `UnidadesMedidaMaestrasYEmpresa`
(ADR-0009) y `PedidosFechaEntregaSoloFecha` (ventana de entrega solo
fecha); los datos de desarrollo se limpiaron antes de aplicarlas. Este
documento fija nombres, relaciones y restricciones para que las specs no
improvisen.

## Convenciones

- Tablas en `snake_case` plural en español (`pedidos`, `pedido_lineas`).
- PK `id` tipo `uuid` en todas las tablas, **UUID v7** generado en el dominio
  con `Identificador.Nuevo()` (nunca fijo ni escrito a mano). Sin datos de
  negocio sembrados por migración (`HasData` prohibido); los catálogos
  garantizados al arranque son los roles y las unidades de medida maestras,
  por nombre/código y con ids generados (ADR-0006, ADR-0009).
- Toda tabla operativa lleva `empresa_id` (excepto `empresas`) y se filtra
  por él en cada consulta (R-12, ADR-0003). `usuarios.empresa_id` es
  nullable mientras la cuenta está pendiente de onboarding.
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
| `usuarios` | email único normalizado, `nombre_completo`, `empresa_id` FK nullable, `activo`, `cliente_id` FK nullable único, `transportista_id` FK nullable único | Extiende las columnas estándar de Identity (hash, etc.); `empresa_id` se asigna en el onboarding |
| `roles` / `usuarios_roles` | nombre | Tablas estándar de Identity renombradas; los 5 roles de usuarios-y-roles.md los garantiza `RolSeederHostedService` al arrancar (UUID v7 generados, sin `HasData`) |
| `usuario_logins` | login de Google (proveedor + clave) | Vincula la cuenta Google a la misma fila de usuario (ADR-0002) |
| `sesiones_usuario` | `usuario_id`, `creado_en`, `ultima_actividad_en`, `expira_en`, `revocado_en` nullable, `revocado_motivo` nullable (`LOGOUT`/`ADMIN`/`INACTIVIDAD`/`DESHABILITADO`) | Una fila por dispositivo/navegador (ADR-0007). La sesión es deslizante: se actualiza en cada petición autenticada y caduca si supera los minutos de inactividad de la empresa |
| `sesiones_token` | `sesion_id`, `token_hash` único (SHA-256 del `jti`), `emitido_en`, `expira_en` | Historial de JWT emitidos en la sesión; nunca el token completo. Acepta tokens emitidos dentro de la ventana de inactividad (concurrencia/desorden) y purga los antiguos al rotar |

### Almacén

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `empresas` | nombre (razón social), `ruc` (11 dígitos), dirección, teléfono nullable, email nullable, `minutos_inactividad_sesion` (default 60, 5-1440), `activo` | `ruc` único; sin semilla: la crea el Administrador en el onboarding (spec-009) |
| `almacenes` | `empresa_id`, nombre, código, `direccion` (obligatoria, máx. 300), `activo` | (empresa_id, código) |
| `taxonomia_zonas` | `empresa_id`, nombre, `activo` | (empresa_id, nombre) sin distinguir mayúsculas en servicio |
| `taxonomia_puntos` | `empresa_id`, código normalizado a mayúsculas, nombre nullable, `activo` | (empresa_id, código) |
| `taxonomia_zona_puntos` | `taxonomia_zona_id`, `taxonomia_punto_id` | PK compuesta; un punto puede estar en varias zonas |
| `zonas` | `almacen_id`, `taxonomia_zona_id` FK, `activo` | (almacen_id, taxonomia_zona_id) |
| `ubicaciones` | `zona_id`, `taxonomia_punto_id` FK, `activo` | (zona_id, taxonomia_punto_id) |

Cada almacén es una sede física con su propia `direccion` (texto libre,
p. ej. jirón/avenida/urbanización), independiente de `empresas.direccion`.
La tabla `ubicaciones` representa el **punto de almacenaje** visible dentro
de una **zona / área**; todo el stock reside siempre en un punto de
almacenaje. No hay siembra automática: al crear un almacén no se crean
zonas ni puntos (`General`/`GENERAL` eliminados por la enmienda de
spec-002 del 2026-12-21).

Enmienda 2026-12-22 (`taxonomia.md`): las zonas y puntos físicos ya no
guardan texto libre, sino que referencian el catálogo lógico de la empresa
(`taxonomia_zonas`/`taxonomia_puntos`). Una zona física solo usa una zona
de taxonomía activa de su empresa y un punto físico solo usa un punto de
taxonomía activo asignado a esa zona de taxonomía; el nombre/código visible
sale de la taxonomía.

### Catálogo y clientes

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `clientes` | `empresa_id`, tipo (`persona`/`empresa`), nombre, email, teléfono, dirección | — |
| `unidades_medida` | maestro global: `codigo` único normalizado a mayúsculas, `nombre`, `descripcion` (guía de uso), `admite_decimales`, `decimales_sugeridos` (0-3), `cantidad_minima_sugerida`, `incremento_sugerido` | `codigo`; lo garantiza `UnidadMedidaSeederHostedService` al arrancar (UUID v7, sin `HasData`; ADR-0009) |
| `empresa_unidades_medida` | `empresa_id`, `unidad_medida_id`, `decimales` (0-3), `cantidad_minima` (> 0), `incremento` (> 0), `activo` | (empresa_id, unidad_medida_id) |
| `productos` | `empresa_id`, SKU, nombre, descripción nullable, `unidad_medida_id` FK a `unidades_medida` (configurada y activa en la empresa), `codigo_barras` nullable (dato, no único; R-10), `requiere_lote bool`, `activo` | (empresa_id, sku) |
| `lotes` | `empresa_id`, `producto_id`, código, `fecha_elaboracion` nullable, `fecha_vencimiento` nullable, `activo` | (empresa_id, producto_id, código) |

Productos y lotes usan baja lógica (`activo = false`): nunca se borran si
otros datos los referencian. El SKU lo carga el usuario (se normaliza a
mayúsculas y se valida único por empresa); el código de barras es solo un
dato de búsqueda textual y puede repetirse entre productos (spec-003).
Enmienda 2026-12-22 (ADR-0009): la unidad de medida deja de ser texto
libre; `productos.unidad_medida_id` referencia el catálogo maestro y debe
corresponder a una unidad configurada y activa en la empresa. Una unidad
configurada no se desactiva si la usan productos activos (409
`UNIDAD_EN_USO`).

### Inventario

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `inventarios` | `empresa_id`, `producto_id`, `almacen_id`, `ubicacion_id` (NOT NULL), `lote_id` nullable, `cantidad numeric(18,3)` | Único por (empresa, producto, almacén, ubicación[, lote]) con índices únicos parciales para el caso `lote_id IS NULL` |
| `movimientos_inventario` | `empresa_id`, tipo (`entrada`/`salida`/`ajuste`), `producto_id`, `almacen_id`, `ubicacion_id`, `lote_id` nullable, cantidad con signo, motivo, `pedido_id` nullable, `usuario_id` | — (libroappend-only: no se edita) |

### Pedidos y trazabilidad

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `pedidos` | `empresa_id`, `almacen_id` (origen), `cliente_id`, `numero` visible (`PED-AAAA-NNNN` por empresa/año), `estado` (CHECK), dirección de entrega, `ventana_entrega_inicio/fin` `date` nullable (solo fecha), notas, `motivo_cancelacion` nullable, `creado_por` | (empresa_id, numero) |
| `pedido_lineas` | `pedido_id`, `producto_id`, `cantidad numeric(18,3) > 0` | (pedido_id, producto_id) único; se agrupan líneas repetidas al guardar; ≥1 línea por pedido; cantidad según configuración de la unidad del producto (R-04, ADR-0009) |
| `eventos_trazabilidad` | `empresa_id`, `pedido_id`, `estado_anterior` nullable, `estado_nuevo`, `usuario_id`, `actor_rol`, nota nullable, `creado_en` | Append-only (R-01); sin `actualizado_en`. Spec-004 inserta el evento inicial (`estado_anterior` nulo → `Registrado`) en la misma transacción del alta |
| `incidencias` | `empresa_id`, `pedido_id`, `tipo`, descripción, `estado` (`abierta`/`resuelta`/`cerrada`), `resolucion` nullable, `creada_por` | — |

### Transporte (Fase 2)

| Tabla | Campos clave | Unicidad |
| --- | --- | --- |
| `transportistas` | `empresa_id`, tipo (`persona`/`empresa`), nombre, email, teléfono, `vehiculo_placa`/`vehiculo_tipo` nullable, `activo` | — |
| `asignaciones_transporte` | `empresa_id`, `pedido_id`, `transportista_id`, `estado` (asignado/recogido/en_ruta/entregado/cancelado), `recogida_programada_inicio/fin`, `entrega_programada_inicio/fin`, `recogido_en`, `entregado_en`, notas | Un pedido solo puede tener una asignación vigente |

## Relaciones (resumen)

```text
empresas 1─N almacenes 1─N zonas 1─N ubicaciones
zonas N─1 taxonomia_zonas;  ubicaciones N─1 taxonomia_puntos
taxonomia_zonas N─N taxonomia_puntos (taxonomia_zona_puntos)
empresas 1─N taxonomia_zonas / taxonomia_puntos / empresa_unidades_medida
unidades_medida 1─N empresa_unidades_medida / productos
empresas 1─N usuarios / clientes / transportistas / productos / pedidos
productos 1─N lotes
inventarios N─1 producto, almacen, ubicacion, lote?
pedidos 1─N pedido_lineas;  1─N eventos_trazabilidad; 1─N incidencias
pedidos 1─1 asignacion_transporte vigente;  N─1 transportista
usuarios N─0..1 cliente;  N─0..1 transportista (cuenta vinculada, Fase 2)
```

## Pendiente por spec

- Índices secundarios por patrones de consulta (filtros de listados).
- Si `pedidos` guarda snapshots (nombre/dirección del cliente al momento
  del pedido) para preservar historia ante cambios del catálogo de clientes.
