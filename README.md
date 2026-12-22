# BovedaWMS

Plataforma web de logística, distribución y trazabilidad de pedidos, para
una operación propia con múltiples almacenes (preparada para multi-empresa),
con portales futuros para clientes y transportistas.

## Estado del proyecto

Fase 0 — definición documental completa en borrador (producto, negocio,
arquitectura detallada, decisiones y specs 001–008), **arquitectura base
creada**, **spec-001 (autenticación), spec-002 (empresa, almacenes, zonas /
áreas y puntos de almacenaje) y spec-003 (productos y lotes) aprobadas e
implementadas; spec-009 (onboarding de la empresa) y spec-004 (pedidos
manuales, clientes y trazabilidad inicial) implementadas y en revisión**:
login correo/Google con **sesión deslizante en cookie `HttpOnly` sin refresh
token** (ADR-0007), administración de usuarios, onboarding de la empresa del
primer Administrador (ADR-0006), configuración de la inactividad de sesión
por el Administrador, estructura y pantalla árbol + detalle (drawer lateral,
alertas SweetAlert), catálogo con productos/lotes, clientes y pedidos
manuales con líneas dinámicas y evento inicial de trazabilidad. Las
migraciones hasta `PedidosManualesYTrazabilidad` están aplicadas en Neon
(sin datos sembrados; los 5 roles se crean al arrancar la API con UUID v7
generados). Falta registrar el primer usuario (nace Administrador sin
empresa, R-13 → onboarding) y completar la verificación en navegador de las
specs 001–003, 009 y 004. Se trabaja directo en `main` (un solo
desarrollador).

El proyecto se desarrolla con **Spec-Driven Development (SDD)**: cada
funcionalidad se especifica y aprueba antes de implementarse, y las
decisiones de arquitectura quedan registradas como ADR.

### Fases previstas

| Fase | Contenido |
| --- | --- |
| 1 — MVP interno | Auth Google + correo/JWT, productos, almacenes/zonas/áreas/puntos de almacenaje, lotes, pedidos manuales, estados y trazabilidad, inventario básico |
| 2 — Portales | Cliente (solo lectura) y Transportista (asignaciones y horarios) |
| 3 — Ampliación | Notificaciones, importación CSV/Excel, rutas multi-parada, lector de códigos de barras, multi-empresa activo |

### Siguiente paso

Levantar la API (`dotnet run`…Api, puerto 5016) y el front
(`npm run dev`, puerto 5173), registrar la **primera cuenta** desde la
pantalla de login (botón «Crea tu cuenta de Administrador» o con Google;
será el Administrador sin empresa, R-13), completar el onboarding de la
empresa y la verificación en navegador de las specs
[001](specs/spec-001-autenticacion-y-roles.md),
[002](specs/spec-002-empresa-almacenes-ubicaciones.md) y
[009](specs/spec-009-empresa-y-onboarding.md).
Detalle de comandos en `docs/development/README.md`.

## Stack tecnológico definido

| Área | Tecnología |
| --- | --- |
| Backend | C# / ASP.NET Core sobre .NET 10 LTS |
| Frontend | React + TypeScript + Vite |
| Base de datos | PostgreSQL (Neon) |
| ORM | Entity Framework Core |
| Proveedor PostgreSQL | Npgsql |
| Arquitectura backend | Modular Monolith + Clean Architecture |
| Diseño de dominio | DDD progresivo |
| API | REST |
| Control de versiones | Git |

No se utilizará Next.js como framework principal ni se integrará
inteligencia artificial dentro del producto.

## Estructura del repositorio

- `AGENTS.md` — instrucciones generales para los agentes de IA.
- `docs/product/` — visión, objetivos, alcance, usuarios y roles.
- `docs/architecture/` — documentación arquitectónica y modelo conceptual.
- `docs/decisions/` — decisiones arquitectónicas (ADR).
- `docs/business/` — glosario, ciclo de vida del pedido y reglas (R-01…).
- `docs/development/` — convenciones y flujo de desarrollo.
- `specs/` — especificaciones de funcionalidades (con su backlog).

## Cómo empezar a trabajar

1. Lee `AGENTS.md` y la documentación de `docs/` que aplique a la tarea.
2. Revisa las especificaciones en `specs/` antes de implementar nada.
3. Si una tarea requiere una decisión nueva, regístrala como ADR en
   `docs/decisions/` antes de aplicarla.
