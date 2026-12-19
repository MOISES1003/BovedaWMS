# Arquitectura — BovedaWMS

## Resumen

BovedaWMS sigue una arquitectura de **Modular Monolith + Clean Architecture**
en el backend, con **DDD progresivo** como enfoque de diseño de dominio y API
**REST**. Este nivel conceptual está cerrado; el detalle técnico vive en los
documentos enlazados abajo y se aprueba antes del primer código.

## Documentos de esta carpeta

| Documento | Contenido |
| --- | --- |
| [`modulos.md`](modulos.md) | Los 8 módulos: responsabilidad, entidades, casos de uso y dependencias |
| [`modelo-de-datos.md`](modelo-de-datos.md) | Tablas PostgreSQL propuestas, relaciones, únicos e índices |
| [`estructura-backend.md`](estructura-backend.md) | Proyectos por capa, carpetas por módulo, reglas de dependencia |
| [`estructura-frontend.md`](estructura-frontend.md) | Features por módulo, ruteo, auth en memoria, cliente HTTP |
| [`api-rest.md`](api-rest.md) | Contrato REST común: auth, errores, listados, acciones de estado |
| [`diseno-interfaz.md`](diseno-interfaz.md) | Pantallas por rol/fase, lenguaje visual y colores de estado |

## Componentes definidos

| Componente | Tecnología definida |
| --- | --- |
| Backend | C# / ASP.NET Core sobre .NET 10 LTS |
| Frontend | React + TypeScript + Vite |
| Base de datos | PostgreSQL alojado en Neon |
| Acceso a datos | Entity Framework Core con Npgsql |
| Autenticación | Google + correo/contraseña, JWT (ADR-0002) |

## Restricciones

- No Next.js como framework principal.
- Sin inteligencia artificial dentro del producto.
- Sin lectura de códigos de barras en el MVP (R-10).
- Sin notificaciones en el MVP (R-11).

## Decisiones pendientes de aprobación (antes del código)

- **ADR-0004** (estructura de proyectos): propuesto en
  [`estructura-backend.md`](estructura-backend.md).
- **ADR-0005** (librerías frontend y UI): propuesto en
  [`estructura-frontend.md`](estructura-frontend.md).
- Spec-001 de autenticación (en revisión).
- Entornos (desarrollo, pruebas, producción) y despliegue.
- Observabilidad y logging transversal.
- Estrategia de pruebas (detalle inicial en `docs/development/`).

## Documentos relacionados

- Producto: [`../product/vision-y-alcance.md`](../product/vision-y-alcance.md)
- Negocio: [`../business/ciclo-de-vida-y-reglas.md`](../business/ciclo-de-vida-y-reglas.md)
- Decisiones: [`../decisions/`](../decisions/README.md)
- Especificaciones: [`../../specs/`](../../specs/README.md)
