# Instrucciones para agentes — BovedaWMS

## Propósito del proyecto

BovedaWMS será una plataforma web de logística, distribución y trazabilidad
de pedidos.

El proyecto se desarrolla con **Spec-Driven Development (SDD)**: primero se
escribe y revisa la especificación, después se implementa. Los agentes de IA
actúan como asistentes de desarrollo, pero toda decisión arquitectónica debe
estar documentada y justificada.

## Stack tecnológico (definido, no negociable sin ADR)

- Backend: C# con ASP.NET Core sobre .NET 10 LTS.
- Frontend: React con TypeScript y Vite.
- Base de datos: PostgreSQL alojado en Neon.
- ORM: Entity Framework Core.
- Proveedor PostgreSQL: Npgsql.
- Arquitectura backend: Modular Monolith + Clean Architecture.
- Diseño de dominio: DDD progresivo.
- API: REST.
- Control de versiones: Git.

Restricciones del stack:

- No utilizar Next.js como framework principal.
- No integrar inteligencia artificial dentro del producto.

## Decisiones de alcance vigentes

- Personal interno de una empresa propia, con **múltiples almacenes**
  desde el MVP; el modelo nace preparado para multi-empresa (ADR-0003).
- Autenticación dual (Google + correo/contraseña) con JWT propio
  (ADR-0002). Sin registro público en el MVP.
- Pedidos con **carga manual** en el MVP; importación CSV/Excel en Fase 3.
- **Ubicaciones y lotes** sí; lectura de códigos de barras no (solo el dato).
- **Sin notificaciones** en el MVP: se enganchan a los eventos de
  trazabilidad en Fase 3.
- Clientes y transportistas (portales) llegan en Fase 2.
- Detalle en `docs/product/` y reglas `R-01…` en `docs/business/`.

## Reglas de trabajo para los agentes

1. Lee primero la documentación relevante (`docs/`, `specs/`) y la
   especificación de la tarea antes de modificar nada.
2. Sin una spec aprobada en `specs/`, no implementes funcionalidades.
3. No inventes reglas de negocio que no estén definidas en `docs/business/`
   o en una spec aprobada. Si algo no está definido, decláralo pendiente.
4. No tomes decisiones arquitectónicas nuevas sin registrarlas como ADR en
   `docs/decisions/` y marcarlas como propuestas pendientes de aprobación.
5. No instales dependencias ni generes código sin que la tarea lo pida
   explícitamente y exista una spec que lo respalde.
6. No crees agentes especializados ni skills sin autorización explícita.
   Excepción vigente: la skill `frontend-design`
   (`.opencode/skills/frontend-design/`), que se usa solo en tareas de
   interfaz frontend.
7. Mantén los cambios mínimos y coherentes con la estructura existente.
8. Documenta en español, de forma concisa y verificable.
9. Proyecto de un solo desarrollador: se trabaja **directo en `main`**,
   con commits pequeños y verificados (ver `docs/development/`).
10. Toda spec sigue el formato obligatorio de `specs/README.md`
    (contexto y problema, objetivo comprobable, alcance y «no tocar»,
    reglas y contratos, escenarios/criterios, diseño y plan de ejecución).

## Estructura del repositorio

- `docs/product/` — visión, objetivos, alcance y usuarios.
- `docs/architecture/` — documentación arquitectónica.
- `docs/decisions/` — registros de decisiones arquitectónicas (ADR).
- `docs/business/` — reglas y procesos de negocio.
- `docs/development/` — convenciones y flujo de desarrollo.
- `specs/` — especificaciones de funcionalidades, previas a su implementación.

## Flujo de trabajo (SDD)

1. Redactar o actualizar la spec en `specs/`.
2. Revisar la spec y, si aplica, registrar la decisión como ADR.
3. Implementar solo lo que la spec define.
4. Verificar contra los criterios de aceptación de la spec.
5. Actualizar la documentación afectada (`docs/business/`, `docs/architecture/`).
