# ADR-0001: Stack tecnológico y arquitectura general

- Estado: Aceptado
- Fecha: 2026-12-17

## Contexto

BovedaWMS será una plataforma web de logística, distribución y trazabilidad
de pedidos, desarrollada con Spec-Driven Development (SDD) y con apoyo de
agentes de IA como asistentes de desarrollo. Antes de escribir cualquier
código, el proyecto necesita fijar su stack y su arquitectura general, para
que todas las especificaciones y decisiones posteriores sean coherentes con
ellos.

## Opciones consideradas

El stack y la arquitectura fueron definidos directamente por el responsable
del proyecto en el encargo inicial; no se evaluaron alternativas adicionales
en este ADR. Cualquier cambio posterior deberá registrarse como un nuevo ADR
que reemplace a este.

## Decisión

- Backend: C# con ASP.NET Core sobre .NET 10 LTS.
- Frontend: React con TypeScript y Vite.
- Base de datos: PostgreSQL alojado en Neon.
- ORM: Entity Framework Core, con Npgsql como proveedor PostgreSQL.
- Arquitectura backend: Modular Monolith + Clean Architecture.
- Diseño de dominio: DDD progresivo.
- API: REST.
- Control de versiones: Git.

Restricciones explícitas:

- No utilizar Next.js como framework principal.
- No integrar inteligencia artificial dentro del producto.

## Consecuencias

- Positivo: un único stack de referencia para specs, ADRs e implementaciones
  futuras; el monolito modular mantiene el sistema operable como una sola
  unidad con límites de módulo claros.
- Negativo / coste: todo cambio de stack o de arquitectura requerirá un nuevo
  ADR aprobado; la estructura interna (proyectos, módulos, despliegue) sigue
  pendiente de decisiones posteriores.
- Pendiente: el detalle de módulos, autenticación, entornos, despliegue,
  observabilidad y estrategia de pruebas se decidirá en ADR posteriores.
