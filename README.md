# BovedaWMS

Plataforma web de logística, distribución y trazabilidad de pedidos, para
una operación propia con múltiples almacenes (preparada para multi-empresa),
con portales futuros para clientes y transportistas.

## Estado del proyecto

Fase 0 — definición documental completa en borrador (producto, negocio,
arquitectura detallada, decisiones y specs 001–008), **arquitectura base
creada** y la **spec-001 (autenticación) implementada en código**: login
correo/Google + JWT + refresh rotatorio, administración de usuarios y
frontend con rutas protegidas (drawer lateral, alertas SweetAlert).
La migración `InicialSpec001` ya está aplicada en Neon; falta crear el
primer usuario (nace Administrador, R-13) y completar la verificación en
navegador de la spec-001. Se trabaja directo en `main` (un solo desarrollador).

El proyecto se desarrolla con **Spec-Driven Development (SDD)**: cada
funcionalidad se especifica y aprueba antes de implementarse, y las
decisiones de arquitectura quedan registradas como ADR.

### Fases previstas

| Fase | Contenido |
| --- | --- |
| 1 — MVP interno | Auth Google + correo/JWT, productos, almacenes/zonas/ubicaciones, lotes, pedidos manuales, estados y trazabilidad, inventario básico |
| 2 — Portales | Cliente (solo lectura) y Transportista (asignaciones y horarios) |
| 3 — Ampliación | Notificaciones, importación CSV/Excel, rutas multi-parada, lector de códigos de barras, multi-empresa activo |

### Siguiente paso

Levantar la API (`dotnet run`…Api, puerto 5016) y el front
(`npm run dev`, puerto 5173), registrar la **primera cuenta** desde la
pantalla de login (botón «Crea tu cuenta de Administrador» o con Google;
será el Administrador, R-13) y completar la verificación en navegador de
la [spec-001](specs/spec-001-autenticacion-y-roles.md) (pasos 6–7).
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
