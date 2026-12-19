# Diseño de interfaz — BovedaWMS

Diseño de la experiencia a nivel de pantallas y lenguaje visual, **sin
código**. Las librerías concretas dependen del ADR-0005; este documento
fija qué pantallas existen, para quién y con qué patrón, para que el
frontend no se improvise pantalla a pantalla.

## Principios

Objetivo de experiencia: interfaz **moderna, intuitiva, fácil de usar y
rápida**, con el mínimo de pasos por tarea.

1. Es una herramienta operativa interna: prima la densidad útil y la
   velocidad de lectura (tablas, filtros, atajos) sobre lo decorativo.
2. La trazabilidad es la pantalla estrella: todo pedido se entiende desde
   su **línea de tiempo** de eventos.
3. El color comunica estado: cada estado del pedido tiene un color fijo en
   toda la app (ver tabla abajo), nunca decorativo al azar.
4. Formularios cortos sobre la misma pantalla (ver «Patrones de
   interacción» abajo); el alta de pedido es la excepción (pantalla única
   completa, sin wizard de varios pasos).
5. Responsive: escritorio para el personal interno; el panel del
   transportista debe funcionar bien en móvil.

## Patrones de interacción

- **Drawer lateral (default):** altas, ediciones y formularios cortos se
  abren en un panel lateral desde la derecha, sin perder el contexto de
  la lista. El modal central se reserva para contenido breve.
- **Alertas centradas tipo SweetAlert:** confirmaciones de acciones
  destructivas o irreversibles (desactivar, cancelar pedido, entregar) y
  avisos puntuales de éxito/error — título claro, icono y botones
  «Cancelar» / acción semántica. La validación de formularios va junto
  al campo, no en alerta.
- **Pocos pasos:** buscar/el elegir con selects autocompletados desde la
  API, valores por defecto sensatos y guardado directo; confirmar solo
  cuando hay riesgo real.

## Lenguaje visual (propuesta, pendiente de tu validación al leer)

- Tema claro, neutro (grises slate), un color de acento (índigo) para
  acciones primarias; sin gradientes ni ilustraciones.
- Tipografía del sistema/UI estándar; números tabulares en tablas.
- Componentes base compartidos: `AppShell` (barra lateral por módulos +
  topbar con empresa y almacén visibles), tablas con filtros, `Badge` de
  estado, `Timeline`, formularios con errores por campo, toasts de
  confirmación (feedback en pantalla; no es el sistema de notificaciones
  por correo de Fase 3).

### Colores de estado del pedido (propuesta)

| Estado | Color |
| --- | --- |
| Registrado | slate (neutro) |
| Validado | blue |
| En preparación | amber |
| Preparado | teal |
| Asignado a transportista | violet |
| Recogido / En ruta | indigo |
| Entregado | green |
| Cancelado | red |
| Devuelto / Incidencia | orange |

## Inventario de pantallas

### Comunes

| Pantalla | Patrón | Notas |
| --- | --- | --- |
| Login | Centrada | Correo/contraseña + botón «Continuar con Google» (spec-001) |
| Sin permisos / 404 | Mensaje claro | No filtrar existencia de recursos de otra empresa |

### Fase 1 — interno (Administrador / Supervisor / Operario)

| Pantalla | Patrón | Rol |
| --- | --- | --- |
| Panel (dashboard) | Tarjetas con conteos por estado + últimos pedidos | Todos |
| Pedidos: lista | Tabla filtrable (estado, almacén, cliente, búsqueda) | Todos; Operario limitado |
| Pedidos: alta manual | Formulario con líneas dinámicas (producto + cantidad) | Supervisor/Admin |
| Pedidos: detalle | Cabecera con estado, líneas, dirección, **timeline de eventos** y acciones de transición según rol | Todos según R-09 |
| Inventario: existencias | Tabla por producto/almacén/ubicación/lote + filtros | Todos (lectura) |
| Inventario: movimientos | Tabla append-only + botón «Registrar movimiento» (drawer con motivo) | Operario/Admin |
| Almacenes | Árbol empresa → almacén → zona → ubicación | Admin (edición) |
| Productos y lotes | Tabla de productos; detalle con sus lotes | Admin (edición) |
| Usuarios | Tabla + alta/edición de rol y empresa, deshabilitar, restablecer contraseña | Solo Administrador |

### Fase 2 — portales

| Pantalla | Patrón | Rol |
| --- | --- | --- |
| Mis pedidos (cliente) | Lista simple + detalle con timeline, solo lectura | Cliente |
| Mis asignaciones (transportista) | Tarjetas por día/horario (móvil primero): recogida programada, entrega programada, botón de hito (recogido/en ruta/entregado), registrar incidencia | Transportista |
| Asignaciones (interno) | En el detalle del pedido: elegir transportista y ventanas horarias | Supervisor/Admin |

## Flujos clave a diseñar en su spec

- Alta manual de pedido (spec-004) y cambio de estado con timeline
  (spec-005): son las dos pantallas que más se usan; su detalle se dibuja
  en la spec, no aquí.
- Login (spec-001): estados de carga/error y retorno tras refresh (401).
