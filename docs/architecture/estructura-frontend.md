# Estructura del frontend — BovedaWMS

React + TypeScript + Vite (ADR-0001). La elección de librerías concretas se
registra en el ADR-0005 (propuesto); esta estructura no depende de ellas
salvo donde se indica.

## Organización de carpetas

```text
src/
  app/
    main.tsx            ← bootstrap + providers
    router.tsx          ← rutas plano, guardas por rol
  auth/
    AuthProvider.tsx    ← sesión (usuario + expiraEn), bootstrap con /auth/me
    RequireRole.tsx     ← guarda de ruta por rol
    RequireEmpresa.tsx  ← sin empresa → /onboarding (ADR-0006)
  lib/
    api.ts              ← cliente HTTP: base URL, cookie (credentials: include), 401/expiración
    env.ts              ← variables VITE_ validadas
  layouts/
    AppShell.tsx        ← sidebar + topbar (empresa/almacén visibles)
  components/
    ui/                 ← primitivos compartidos (Button, Table, Modal/Drawer, Badge, SelectAutocomplete…)
    ui/SelectAutocomplete.tsx ← combobox accesible con Downshift (ADR-0008)
    StatusBadge.tsx     ← color por estado del pedido (ver diseno-interfaz.md)
    Timeline.tsx        ← línea de tiempo de trazabilidad reutilizable
  features/
    identidad/          ← Login (correo + botón Google), onboarding de empresa, usuarios admin
    almacen/            ← almacenes, zonas / áreas, puntos de almacenaje (tabla ubicaciones) y taxonomía
    catalogo/           ← productos, lotes y unidades de medida (maestro + configuración de empresa)
    inventario/         ← existencias y movimientos
    pedidos/            ← lista, alta manual, detalle + timeline
    trazabilidad/       ← historial e incidencias (integrado en pedidos)
    transporte/         ← Fase 2: asignaciones (interno) y panel transportista
    portal-cliente/     ← Fase 2: «Mis pedidos»
```

Cada feature tiene, si aplica: `pages/`, `components/`, `api.ts` (llamadas
al backend tipadas), `types.ts`. Nada fuera de `features/` conoce los
detalles de un módulo.

Implementado en `features/catalogo/` (spec-003): `pages/ProductosPage.tsx`
(tabla filtrable y altas/ediciones en drawer), `components/LotesDrawer.tsx`
(lotes del producto) y `components/BuscadorProducto.tsx` (búsqueda de
productos activos reutilizable en los formularios de Pedidos e Inventario).

Implementado en `features/pedidos/` (spec-004): `pages/PedidosPage.tsx`
(lista filtrable por estado, almacén, cliente y búsqueda con `StatusBadge`),
`pages/PedidoDetallePage.tsx`, `pages/PedidoNuevoPage.tsx` y
`pages/PedidoEditarPage.tsx` (pantalla única con `components/PedidoForm.tsx`
y editor de líneas: producto + cantidad + «Agregar», líneas con unidad
visible, `−` / `+` por incremento/mínimo y «Quitar»), `pages/ClientesPage.tsx`
y `components/ClienteDrawer.tsx` (alta rápida de cliente desde el pedido,
CA-03, sin perder lo tecleado). Rutas `/pedidos`, `/pedidos/nuevo`,
`/pedidos/:id`, `/pedidos/:id/editar` y `/clientes`; en el sidebar solo el
Supervisor/Administrador ve las acciones de alta y edición.

Enmienda 2026-12-22: `components/ui/SelectAutocomplete.tsx` (Downshift,
ADR-0008) sustituye a todos los `<select>` nativos —formularios, filtros de
listados, selector de almacén de la topbar y `ClienteDrawer`— y
`BuscadorProducto` se reescribe sobre `useCombobox` excluyendo los
productos ya agregados. Nuevas pantallas: `/taxonomia`
(`features/almacen/pages/TaxonomiaPage.tsx`: árbol empresa → zonas →
puntos, drawers y SweetAlert) y `/unidades`
(`features/catalogo/pages/UnidadesPage.tsx`: maestro + configuración de la
empresa). `AlmacenesPage` deja el texto libre y elige taxonomía con
`SelectAutocomplete`; `ProductosPage` elige la unidad configurada y
`OnboardingEmpresaPage` pide seleccionar y configurar las unidades de
medida iniciales. `PedidoForm` usa campos de fecha sin hora (`type=date`).

## Decisiones de estructura (propuestas ADR-0005)

| Necesidad | Propuesta | Alternativa descartada por ahora |
| --- | --- | --- |
| Ruteo | React Router | Enrutado manual (reinventar guardas) |
| Datos del servidor | TanStack Query | Estado global tipo Redux (innecesario: la verdad vive en la API) |
| HTTP | `fetch` nativo con wrapper propio (`lib/api.ts`) | Axios (una dependencia menos que mantener) |
| Formularios | React Hook Form + Zod | Formularios controlados a mano |
| UI | Componentes propios sobre primitivos accesibles (Radix) + Tailwind CSS | MUI/AntD (pesados y con estética ajena) |
| Alertas | SweetAlert2 (confirmaciones y avisos tipo SweetAlert) | Diálogos propios para cada alerta; `window.alert/confirm` nativos |
| Selects autocompletados | Downshift (`useCombobox`) en `SelectAutocomplete` (ADR-0008) | `<select>` nativo o dropdown manual |

Para un proyecto **personal con un solo desarrollador**, prima el mínimo de
dependencias que se justifique en pantalla: si una librería no se usa en la
Fase 1, no se instala.

## Autenticación en el frontend

- El frontend **no maneja ningún token** (ADR-0007): el JWT vive en la cookie
  `HttpOnly` `boveda_sesion` que el navegador envía sola con
  `credentials: 'include'`. No existe `tokenStore.ts` ni `POST /auth/refresh`.
- El backend renueva la sesión en cada respuesta autenticada mediante
  `Set-Cookie` y la cabecera `X-Sesion-Expira-En` (expuesta por CORS). El
  cliente (`lib/api.ts`) propaga esa fecha a `AuthProvider`, que programa el
  cierre por inactividad comparando la fecha **absoluta** con el reloj y
  reevaluando al volver a la pestaña (`visibilitychange`, `focus`,
  `pageshow`) y cada 30 s, sin depender de que el navegador no congele el
  `setTimeout`.
- Al recibir un `401` en un endpoint protegido (o al vencer la fecha), el
  frontend limpia el usuario y la caché de React Query; `RequireRole`
  redirige a `/login`. React Query no reintenta 401/403.
  Detalle y diagnóstico de 401:
  [`../development/sesion-y-renovacion-token.md`](../development/sesion-y-renovacion-token.md).
- El botón de Google usa Google Identity Services: obtiene el ID token y lo
  envía a `POST /api/v1/auth/google` (ver api-rest.md).
- `POST /api/v1/auth/logout` cierra la sesión actual; «Cerrar sesión en todos
  los dispositivos» (`POST /api/v1/auth/logout-all`) revoca las sesiones de
  BovedaWMS del usuario sin tocar su sesión de Google.
- Rutas protegidas por rol con `RequireRole`: un Cliente nunca monta las
  rutas internas (R-08 se refuerza también en servidor).
- `RequireEmpresa` bloquea el shell interno mientras `user.empresaPendiente`
  sea `true` y redirige a `/onboarding` (fuera del shell). El formulario
  registra la empresa con `POST /api/v1/empresa`; el backend reemite el JWT
  con `empresaId` en la misma respuesta y `AuthProvider.crearEmpresa`
  actualiza el usuario con `GET /auth/me`.
- El Administrador configura los minutos de inactividad en
  `/admin/configuracion` (`ConfiguracionSesionPage` → `PUT
  /api/v1/empresa/actual/sesion`).

## Variables de entorno

- `VITE_API_URL` — base de la API.
- `VITE_GOOGLE_CLIENT_ID` — client id público de Google (no es secreto).

## Skill de diseño para agentes (uso estratégico)

El proyecto incluye la skill **`frontend-design`**
(`.opencode/skills/frontend-design/SKILL.md`). Los agentes la cargan
**solo en tareas de interfaz** (pantallas, componentes, formularios,
modales/drawers, estilos) y aplican sus principios junto con
[`diseno-interfaz.md`](diseno-interfaz.md). No aplica a backend, base de
datos, reglas de negocio ni documentación: en esas tareas no se invoca.

## Pendiente

- Confirmar librerías concretas en ADR-0005 antes de instalar nada.
- Estrategia de tests de frontend (se decide con docs/development/).
