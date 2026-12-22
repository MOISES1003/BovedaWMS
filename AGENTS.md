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
11. **Cierre de spec:** al terminar la implementación de una spec, pide al
    responsable que la revise; solo cuando él lo confirme, actualiza su
    estado a **Aprobada** (y deja constancia). El agente nunca marca una
    spec como aprobada por iniciativa propia.
12. **Cambios sobre algo ya especificado o implementado:** no reescribas la
    spec en silencio; añade una **enmienda** fechada con el motivo/ADR y
    actualiza los documentos canónicos en el mismo trabajo (ver
    `docs/development/README.md`, «Gestión de cambios»).

## Estructura del repositorio

- `docs/product/` — visión, objetivos, alcance y usuarios.
- `docs/architecture/` — documentación arquitectónica.
- `docs/decisions/` — registros de decisiones arquitectónicas (ADR).
- `docs/business/` — reglas y procesos de negocio.
- `docs/development/` — convenciones y flujo de desarrollo.
- `specs/` — especificaciones de funcionalidades, previas a su implementación.

## Mapa de lectura por tarea

Los agentes nuevos no comparten memoria de conversaciones anteriores: la
verdad está en el repositorio. Antes de tocar algo, lee lo que aplique:

- **Autenticación, usuarios, roles y sesión:** `docs/product/usuarios-y-roles.md`,
  `docs/business/ciclo-de-vida-y-reglas.md` (R-02/R-08/R-12/R-13),
  `specs/spec-001-…`, `specs/spec-009-…`, `docs/architecture/api-rest.md`,
  `docs/decisions/ADR-0002-…`, `docs/decisions/ADR-0006-…`.
- **Empresa y onboarding:** `specs/spec-009-empresa-y-onboarding.md`,
  `docs/architecture/modelo-de-datos.md`, `docs/architecture/api-rest.md`,
  `docs/architecture/diseno-interfaz.md`, `docs/business/glosario.md`
  (R-12, R-13, ADR-0003, ADR-0006).
- **Estructura (almacenes, zonas, ubicaciones):** `specs/spec-002-…`,
  `docs/architecture/modelo-de-datos.md`, `docs/architecture/api-rest.md`,
  `docs/architecture/estructura-frontend.md`, ADR-0003, ADR-0006.
- **Frontend/UI:** `docs/architecture/diseno-interfaz.md`,
  `docs/architecture/estructura-frontend.md`, ADR-0005 y la skill
  `frontend-design`.
- **Decisiones y arquitectura:** `docs/architecture/README.md`,
  `docs/decisions/README.md` (índice de ADR y estados).
- **Flujo, pruebas y cambios:** `docs/development/README.md`,
  `specs/README.md`.

## Flujo de trabajo (SDD)

1. Redactar o actualizar la spec en `specs/` y, si aplica, registrar la
   decisión como ADR en `docs/decisions/`.
2. El responsable revisa y aprueba la spec. Una spec en estado «En
   revisión» no se implementa sin que el responsable autorice expresamente
   implementarla y revisarla al final.
3. Implementar solo lo que la spec define.
4. Verificar contra los criterios de aceptación de la spec y marcar el plan
   de ejecución.
5. Actualizar la documentación afectada (`docs/business/`,
   `docs/architecture/`, `docs/development/`).
6. **Cierre:** pedir al responsable que revise la spec terminada; cuando
   confirme, actualizar su estado a **Aprobada**.
7. **Si el cambio surge después:** registrar ADR nuevo o enmienda fechada de
   la spec afectada, actualizar los docs canónicos en el mismo trabajo y no
   reescribir el historial.
