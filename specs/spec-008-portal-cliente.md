# Spec 008: Portal del cliente

- Estado: En revisión
- Fecha: 2026-12-17
- Fase: 2

## Contexto y problema

El cliente no tiene forma de saber cómo va su pedido: pregunta por
teléfono/WhatsApp y el personal responde de memoria. Esta spec abre la
consulta de solo lectura de sus propios pedidos con la misma trazabilidad
que ve el personal interno (R-01/R-08).

## Objetivo comprobable

Un cliente con cuenta entra y, en ≤3 toques (entrar → ver lista → abrir
pedido), ve el estado actual y la línea de tiempo completa de **sus**
pedidos; ningún pedido ajeno es alcanzable por la interfaz ni por la API.

## Alcance y «no tocar»

- Incluye:
  - Cuenta de cliente: el Administrador crea el usuario (rol Cliente) y
    lo vincula al registro de cliente de la spec-004
    (`cliente_id` en el usuario), con los dos métodos de la spec-001.
  - «Mis pedidos»: lista de sus pedidos con estado, almacén de origen si
    aplica mostrarlo, fecha y número visible.
  - Detalle de pedido en solo lectura: líneas, dirección de entrega,
    ventanas programadas si existen (spec-007), nombre del transportista
    asignado si existe, e **historia de eventos** completa.
  - Cierre de sesión y rutas protegidas del portal (`/portal/*`).
- No incluye:
  - Registro público de clientes ni recuperación por correo (Fase 3).
  - Crear/editar/cancelar pedidos desde el portal.
  - Mensajería con el almacén, facturas, pagos o descargas.
  - Notificaciones de cambios de estado (Fase 3, R-11): el cliente entra
    a consultar cuando quiere.
  - Datos de contacto del transportista (email/teléfono): solo su nombre
    visible si la empresa lo decide en la revisión de esta spec.
- No tocar:
  - Autenticación de la spec-001 (mismos endpoints, nuevo rol/enlace).
  - Endpoints internos: el portal consume los mismos recursos **filtrados
    en servidor**, no rutas nuevas de pedidos.

## Reglas y contratos

- R-08: el Cliente solo accede a pedidos de su `cliente_id` vinculado.
- R-12: sin empresa/cliente resuelto en el token → sin datos.
- Pedido ajeno por API → 404 (no revelar existencia, api-rest.md).
- Contratos: reutiliza `GET /api/v1/pedidos` y `GET /api/v1/pedidos/{id}`
  (+`/eventos`) con filtro forzado en servidor por el cliente del token;
  `GET /api/v1/auth/me` expone el enlace para la UI. Sin endpoints de
  escritura para este rol (toda escritura → 403).

## Escenarios / criterios de aceptación

- CA-01: Dado un cliente con cuenta vinculada, cuando entra al portal,
  entonces ve solo sus pedidos, del más reciente al más antiguo.
- CA-02: Dado un pedido suyo con eventos, cuando abre el detalle,
  entonces ve el estado actual con su color y la línea de tiempo completa
  (mismo componente que el interno).
- CA-03: Dado el id de un pedido de otro cliente, cuando el Cliente lo
  pide por API o por URL, entonces recibe 404 y no ve ningún dato.
- CA-04: Dado un usuario interno (Operario), cuando entra a `/portal`,
  entonces es redirigido a su panel interno, no al portal.
- CA-05: Dado un cliente sin cuenta vinculada, cuando intenta entrar (o
  un usuario con rol Cliente sin `cliente_id`), entonces no ve pedidos y
  la UI muestra «cuenta pendiente de vinculación» sin datos.
- CA-06: Cuando el pedido tiene transportista asignado (spec-007), el
  detalle del portal muestra su nombre y las ventanas programadas.

## Diseño de la solución

Ref.: `modulos.md` (§8 Portales), `spec-001` (roles y vinculación),
`spec-005` (línea de tiempo), `diseno-interfaz.md` («Mis pedidos»).

- Backend: sin tablas nuevas (salvo el enlace usuario↔cliente ya previsto
  en el modelo). El filtrado por cliente se aplica en servidor desde el
  token, también si el cliente envía parámetros manipulados.
- Frontend: feature `portal-cliente` con layout reducido (sin sidebar de
  módulos internos), lista → detalle en móvil y escritorio; comparte
  `Timeline` y `StatusBadge`. Sin drawers de edición: no hay nada que
  editar; los errores se muestran en página completa simple.
- El alta/vinculación de la cuenta se hace desde la pantalla de Usuarios
  interna (spec-001), eligiendo el cliente del catálogo (spec-004).

## Plan de ejecución

- [ ] 0. Puerta: spec-004 y spec-005 aprobadas (spec-007 para CA-06).
- [ ] T1. Backend: enlace usuario↔cliente + filtro forzado en endpoints
      de pedidos/eventos por rol Cliente. Verificación: CA-03 y CA-05 por
      API.
- [ ] T2. Frontend: rutas `/portal/*`, lista y detalle de solo lectura con
      timeline reutilizada. Verificación: CA-01, CA-02, CA-04.
- [ ] T3. Ajuste fino: nombre de transportista y ventanas si spec-007
      está aprobada. Verificación: CA-06.
- [ ] T4. Pruebas: aislamiento entre dos clientes de prueba (lista y por
      id directo); commit en `main`.
- Riesgos: clientes de la spec-004 cargados sin datos de cuenta — se
  mitiga con CA-05 (mensaje claro, cero datos) en lugar de fallos mudos.
