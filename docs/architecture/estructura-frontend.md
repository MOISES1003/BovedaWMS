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
    AuthProvider.tsx    ← sesión en memoria (access token), refresh automático
    RequireRole.tsx     ← guarda de ruta por rol
  lib/
    api.ts              ← cliente HTTP: base URL, JWT, refresh ante 401
    env.ts              ← variables VITE_ validadas
  layouts/
    AppShell.tsx        ← sidebar + topbar (empresa/almacén visibles)
  components/
    ui/                 ← primitivos compartidos (Button, Table, Modal/Drawer, Badge…)
    StatusBadge.tsx     ← color por estado del pedido (ver diseno-interfaz.md)
    Timeline.tsx        ← línea de tiempo de trazabilidad reutilizable
  features/
    identidad/          ← Login (correo + botón Google), usuarios admin
    almacen/            ← almacenes, zonas, ubicaciones
    catalogo/           ← productos y lotes
    inventario/         ← existencias y movimientos
    pedidos/            ← lista, alta manual, detalle + timeline
    trazabilidad/       ← historial e incidencias (integrado en pedidos)
    transporte/         ← Fase 2: asignaciones (interno) y panel transportista
    portal-cliente/     ← Fase 2: «Mis pedidos»
```

Cada feature tiene, si aplica: `pages/`, `components/`, `api.ts` (llamadas
al backend tipadas), `types.ts`. Nada fuera de `features/` conoce los
detalles de un módulo.

## Decisiones de estructura (propuestas ADR-0005)

| Necesidad | Propuesta | Alternativa descartada por ahora |
| --- | --- | --- |
| Ruteo | React Router | Enrutado manual (reinventar guardas) |
| Datos del servidor | TanStack Query | Estado global tipo Redux (innecesario: la verdad vive en la API) |
| HTTP | `fetch` nativo con wrapper propio (`lib/api.ts`) | Axios (una dependencia menos que mantener) |
| Formularios | React Hook Form + Zod | Formularios controlados a mano |
| UI | Componentes propios sobre primitivos accesibles (Radix) + Tailwind CSS | MUI/AntD (pesados y con estética ajena) |
| Alertas | SweetAlert2 (confirmaciones y avisos tipo SweetAlert) | Diálogos propios para cada alerta; `window.alert/confirm` nativos |

Para un proyecto **personal con un solo desarrollador**, prima el mínimo de
dependencias que se justifique en pantalla: si una librería no se usa en la
Fase 1, no se instala.

## Autenticación en el frontend

- El access token JWT vive **solo en memoria** (contexto React): nunca en
  `localStorage` (ADR-0002 y spec-001).
- El cliente llama a `POST /api/v1/auth/refresh` con la cookie `HttpOnly`
  cuando recibe un 401, reintenta la petición original una vez, y si el
  refresh falla, vuelve a `/login`.
- La renovación es **proactiva y single-flight** (`lib/api.ts`): si al token
  le quedan ≤ 2 min se renueva antes de consultar, y las renovaciones
  concurrentes comparten una sola petición (el backend rota la cookie; dos
  refresh en paralelo revocarían la cadena por aparentar reúso). React Query
  no reintenta 401/403. Detalle y diagnóstico de 401:
  [`../development/sesion-y-renovacion-token.md`](../development/sesion-y-renovacion-token.md).
- El botón de Google usa Google Identity Services: obtiene el ID token y lo
  envía a `POST /api/v1/auth/google` (ver api-rest.md).
- Rutas protegidas por rol con `RequireRole`: un Cliente nunca monta las
  rutas internas (R-08 se refuerza también en servidor).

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
