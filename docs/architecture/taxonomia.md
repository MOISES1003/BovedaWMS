# Taxonomía de zonas y puntos de almacenaje - BovedaWMS

Enmienda del 2026-12-22 a la spec-002. Separa el **catálogo lógico** de la
empresa (taxonomía) de su **estructura física** por almacén para evitar
texto libre y garantizar que cada almacén solo use zonas y puntos
permitidos.

## Concepto

- **Zona de taxonomía** (`taxonomia_zonas`): nombre lógico de una zona /
  área de la empresa (p. ej. Recepción, Picking, Despacho). Única por
  empresa (sin distinguir mayúsculas) y con baja lógica (`activo`).
- **Punto de taxonomía** (`taxonomia_puntos`): punto de almacenaje lógico
  de la empresa, identificado por un `codigo` normalizado a mayúsculas
  (p. ej. `A1-P2-N3`), único por empresa, con `nombre` opcional y baja
  lógica (`activo`).
- **Asignación zona–punto** (`taxonomia_zona_puntos`): un punto puede
  pertenecer a **varias** zonas de taxonomía y una zona puede agrupar
  varios puntos. La relación es explícita y la gestiona el Administrador.

## Estructura física

| Tabla física | Antes | Ahora |
| --- | --- | --- |
| `zonas` (por almacén) | `nombre` libre | `taxonomia_zona_id` FK → `taxonomia_zonas`; único `(almacen_id, taxonomia_zona_id)` |
| `ubicaciones` (por zona física) | `codigo` libre | `taxonomia_punto_id` FK → `taxonomia_puntos`; único `(zona_id, taxonomia_punto_id)` |

Reglas:

1. Una zona física solo puede seleccionar una zona de taxonomía **de su
   empresa** y **activa**.
2. Un punto físico solo puede seleccionar un punto de taxonomía de la
   empresa, activo y **asignado a la zona de taxonomía de la zona física**
   (regla «una zona física solo usa puntos asignados a su zona de
   taxonomía»). Si no está asignado → `400 UBICACION_PUNTO_FUERA_DE_ZONA`.
3. No hay texto libre para zonas ni puntos en la pantalla Almacenes: se
   elige desde listas (`SelectAutocomplete`, ADR-0008).
4. El nombre visible de la zona física y el código visible del punto físico
   salen de la taxonomía; no se duplican en las tablas físicas.
5. No se elimina una asignación zona–punto si algún almacén de la empresa
   tiene una zona física de esa zona de taxonomía con un punto físico de
   ese punto → `409 TAXONOMIA_PUNTO_EN_USO`.
6. Baja lógica: zonas y puntos de taxonomía se desactivan (`activo=false`),
   nunca se borran si están referenciados. Las zonas/puntos físicos
   existentes conservan su referencia; las altas nuevas exigen taxonomía
   activa.

## API

Escritura solo Administrador; lectura roles internos; todo acotado a la
empresa del token (R-12); id de otra empresa → 404.

| Método y ruta | Descripción |
| --- | --- |
| `GET /api/v1/taxonomia` | Catálogo de la empresa: zonas (con sus puntos asignados) y todos los puntos |
| `POST /api/v1/taxonomia/zonas` | Crea zona de taxonomía `{ nombre }` (201) |
| `PUT /api/v1/taxonomia/zonas/{id}` | Edita nombre y/o `activo` |
| `POST /api/v1/taxonomia/puntos` | Crea punto de taxonomía `{ codigo, nombre? }` (201) |
| `PUT /api/v1/taxonomia/puntos/{id}` | Edita código, nombre y/o `activo` |
| `POST /api/v1/taxonomia/zonas/{id}/puntos` | Asigna `{ puntoId }` a la zona (idempotente) |
| `DELETE /api/v1/taxonomia/zonas/{id}/puntos/{puntoId}` | Quita la asignación si no está en uso |

Errores estables: `TAXONOMIA_ZONA_DUPLICADA` (409),
`TAXONOMIA_PUNTO_DUPLICADO` (409), `TAXONOMIA_PUNTO_EN_USO` (409),
`UBICACION_PUNTO_FUERA_DE_ZONA` (400), `ZONA_TAXONOMIA_DUPLICADA` (409),
`UBICACION_TAXONOMIA_DUPLICADA` (409).

## Pantalla `/taxonomia`

- Árbol empresa → zonas de taxonomía → puntos asignados.
- Alta/edición de zonas y puntos en drawer lateral; asignar/quitar puntos
  desde la zona seleccionada; desactivar con alerta SweetAlert.
- Pantalla `Almacenes`: al crear/editar una zona física se elige una zona
  de taxonomía; al crear/editar un punto físico se elige un punto del
  catálogo filtrado a los asignados a la zona de taxonomía.
