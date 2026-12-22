# Módulos del sistema — BovedaWMS

El backend es un **monolito modular**: una sola aplicación y una sola base
PostgreSQL, organizada en módulos con responsabilidades claras. Los módulos
se comunican dentro del mismo proceso a través de la capa de aplicación
(servicios/interfaces por módulo y eventos de dominio en memoria); no hay
red ni servicios externos entre ellos.

## Ficha por módulo

### 1. Identidad (Fase 1)

- **Responsabilidad:** cuentas de usuario, roles, autenticación (Google +
  correo/contraseña), sesión deslizante en cookie `HttpOnly` y administración
  de usuarios.
- **Entidades:** Usuario, Rol, SesionUsuario, SesionToken (ver
  modelo-de-datos.md).
- **Casos de uso:** login, logout/logout-all, rotación deslizante del JWT e
  inactividad, alta/deshabilitación de usuarios, asignación de rol y empresa,
  restablecer contraseña (spec-001, ADR-0007).
- **Publica:** — (su salida es la identidad de quien actúa en el resto).
- **Depende de:** ningún módulo de negocio.

### 2. Almacén (Fase 1)

- **Responsabilidad:** estructura física y organizativa: empresas,
  almacenes (sedes con dirección propia), zonas / áreas y puntos de
  almacenaje (tabla `ubicaciones`). Sin siembra automática.
- **Entidades:** Empresa, Almacén, Zona, Ubicación.
- **Casos de uso:** CRUD de almacenes/zonas/puntos de almacenaje, árbol
  físico por empresa.
- **Depende de:** Identidad (actor). Es raíz de aislamiento (ADR-0003).

### 3. Catálogo (Fase 1)

- **Responsabilidad:** productos (SKU, unidad, código de barras como dato)
  y lotes con caducidad opcional.
- **Entidades:** Producto, Lote.
- **Depende de:** Almacén (empresa). Lo consumen Inventario y Pedidos.

### 4. Inventario (Fase 1)

- **Responsabilidad:** existencias por producto/almacén/punto de
  almacenaje/lote y movimientos (entrada, salida, ajuste) — reglas R-06 y
  R-07.
- **Entidades:** Inventario, MovimientoInventario.
- **Casos de uso:** registrar movimientos, consultar stock, ajustes con
  motivo.
- **Depende de:** Catálogo y Almacén. Lo consume Pedidos (preparación).

### 5. Pedidos (Fase 1)

- **Responsabilidad:** pedidos y sus líneas, ciclo de vida completo,
  cancelaciones con motivo — reglas R-03, R-04, R-05 y R-09.
- **Entidades:** Pedido (agregado raíz), LíneaPedido, Cliente como dato
  referenciado.
- **Depende de:** Catálogo (productos), Almacén (origen), Inventario
  (disponibilidad en preparación) y Trazabilidad (registra cada evento).
- **Publica:** eventos de cambio de estado (base de Trazabilidad y de las
  futuras notificaciones, R-11).

### 6. Trazabilidad (Fase 1)

- **Responsabilidad:** historial inmutable de eventos de estado e
  incidencias — reglas R-01 y R-02.
- **Entidades:** EventoTrazabilidad, Incidencia.
- **Casos de uso:** registrar evento (automático al cambiar estado),
  registrar/resolver incidencia, consultar historial por pedido.
- **Depende de:** Pedidos (contexto). Es de solo lectura/append: nunca se
  edita ni borra un evento.

### 7. Transporte (Fase 2)

- **Responsabilidad:** asignación de transportista a un pedido, horarios
  programados de recogida/entrega y registro de hitos (recogido, en ruta,
  entregado).
- **Entidades:** Transportista (dato maestro), AsignaciónTransporte.
- **Depende de:** Pedidos (transición «Asignado»), Trazabilidad (cada hito
  es un evento). Una asignación = un pedido en MVP; rutas multi-parada en
  Fase 3.

### 8. Portales (Fase 2, capa de presentación)

- **Responsabilidad:** las pantallas y endpoints de Cliente y Transportista.
  No es un módulo de dominio: no tiene entidades propias.
- **Depende de:** Pedidos, Trazabilidad y Transporte, filtrados por
  propiedad/asignación según el rol (R-08).

## Módulos futuros (no existen todavía)

| Módulo | Fase | Nota |
| --- | --- | --- |
| Notificaciones | 3 | Se suscribe a los eventos de Trazabilidad (R-11); hoy solo existe el *hook* (el evento) |
| Importación | 3 | Carga masiva de pedidos (CSV/Excel) sobre el módulo Pedidos |
| Códigos de barras | 3 | Lectura con lector sobre Inventario/Catálogo; el dato ya existe (R-10) |

## Reglas de interacción entre módulos

1. Un módulo nunca toca las tablas de otro directamente desde su servicio:
   pide datos al servicio del módulo dueño.
2. Los cambios de estado de un pedido y su evento de trazabilidad se
   guardan en **una misma transacción**.
3. Todo acceso se acota a la empresa del usuario (R-12), lo resuelva el
   módulo dueño del dato.
4. Ningún módulo nuevo se crea sin actualizar este documento y, si implica
   una decisión, su ADR.
