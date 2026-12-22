# Desarrollo — BovedaWMS

## Enfoque: Spec-Driven Development (SDD)

El desarrollo sigue este ciclo:

1. **Especificar**: redactar la funcionalidad en `specs/` con el formato
   obligatorio (contexto y problema, objetivo comprobable, alcance y
   «no tocar», reglas y contratos, escenarios/criterios de aceptación,
   diseño de la solución y plan de ejecución).
2. **Decidir**: si hay una decisión de arquitectura, registrarla como ADR en
   `docs/decisions/` (estado «Propuesto» hasta su aprobación).
3. **Implementar**: solo tras la aprobación de la spec, y solo lo que la spec
   define, siguiendo su plan de ejecución.
4. **Verificar**: comprobar la implementación contra los escenarios (CA)
   de la spec.
5. **Documentar**: reflejar en `docs/business/` y `docs/architecture/` lo que
   haya cambiado.

Los agentes de IA son asistentes de desarrollo: proponen y ejecutan tareas
acotadas, pero las decisiones quedan registradas y justificadas en el
repositorio (ver `AGENTS.md`).

### Gestión de cambios (enmiendas y ADR)

Los agentes nuevos no recuerdan conversaciones pasadas: solo leen el
repositorio. Por eso **todo cambio debe quedar escrito** en el archivo que
corresponde y en el mismo trabajo que el código:

| Tipo de cambio | Dónde se registra |
| --- | --- |
| Decisión de arquitectura, stack, seguridad o alcance estructural | ADR nuevo en `docs/decisions/` (estado «Propuesto» hasta que el responsable lo apruebe). Si sustituye a otro, el anterior pasa a «Reemplazado por ADR-XXXX». |
| Comportamiento, contrato o criterio de una funcionalidad ya especificada | **Enmienda** en la spec afectada: fecha, motivo/ADR y ajuste de reglas, CA y plan. No se reescribe la spec borrando lo anterior. |
| Regla de negocio (`R-NN`) | `docs/business/ciclo-de-vida-y-reglas.md` (y `glosario.md` si cambia un término) + enmienda en las specs afectadas. |
| Modelo de datos | `docs/architecture/modelo-de-datos.md` + migración EF revisada + enmienda en la spec del módulo. |
| Endpoint o contrato de API | `docs/architecture/api-rest.md` + enmienda de la spec + `api-rest.md` como referencia para el frontend. |
| Pantalla, flujo o estructura del frontend | `docs/architecture/diseno-interfaz.md` / `estructura-frontend.md` + enmienda de la spec. |
| Herramienta, comando o proceso de desarrollo | `docs/development/README.md`. No requiere ADR. |

Orden de trabajo ante un cambio: **(1)** ADR si es decisión arquitectónica;
**(2)** enmienda de la(s) spec(s); **(3)** implementar y probar; **(4)**
actualizar los docs canónicos; **(5)** si aplica, commit pequeño que incluye
código + migración + spec + docs. Ejemplo real: ADR-0006, enmiendas de
spec-001/spec-002 y actualización de `modelo-de-datos.md`, `api-rest.md`,
glosario y reglas en el mismo trabajo que la migración y los tests.

### Estados y cierre de una spec

- **Borrador** → se está redactando; no se implementa.
- **En revisión** → redactada o terminada, pendiente de que el responsable
  la revise; no se implementa salvo autorización expresa para implementarla
  y revisarla al final.
- **Aprobada** → el responsable la revisó y confirmó.

Al terminar la implementación de una spec, el agente **pregunta al
responsable si la revisa y da el visto bueno**; solo cuando lo confirma se
cambia el estado a **Aprobada** y se anota la fecha en la propia spec. El
agente no marca una spec como aprobada por su cuenta.

## Git: directo en `main` (proyecto de un solo desarrollador)

- Se trabaja **directo en `main`**, sin ramas por funcionalidad: para un
  único desarrollador las ramas solo añaden fricción.
- Commits pequeños, uno por paso verificado del plan de ejecución de la
  spec, con formato Conventional Commits en español descriptivo:
  `feat(spec-001): login con Google y JWT`, `docs: …`, `fix: …`,
  `chore: …`.
- Si un cambio sale mal, se deshace con `git revert` (commit inverso)
  en lugar de reescribir historia.
- Sin secretos jamás commiteados (ver variables de entorno abajo). Si algo
  se escapa por descuido: revertir y **rotar el secreto** de inmediato.

## Definition of done (por spec)

Una funcionalidad está terminada solo si:

- Cumple todos los criterios de aceptación (CA) de su spec.
- El plan de ejecución de la spec quedó marcado paso a paso.
- Compila/build en verde y pasa formato y lint (herramientas según
  scaffolding).
- Si cambió el modelo de datos, hay migración EF revisada.
- No hay secretos ni datos de ejemplo reales en el repo.
- La documentación afectada (`architecture/`, `business/`,
  `development/`) quedó actualizada en el mismo trabajo.

## Pruebas (estrategia inicial, gradual)

- **Unitarias** de reglas de dominio puras (transiciones del pedido,
  movimientos de inventario, tokens con reloj controlado).
- **Integración API** sobre los flujos críticos de cada spec (auth,
  pedidos, inventario), con `WebApplicationFactory` y EF Core InMemory sobre
  la app completa, sin tocar Neon. Las pruebas manuales o de humo contra la
  base Neon de desarrollo van aparte y no sustituyen a los tests.
- **Manual/verificación guiada** contra los CA en cada spec; suites E2E
  de navegador solo si un flujo lo justifica (p. ej. login Google).
- Todo test existe por un CA concreto: nada de cobertura por cobertura.

## Entorno local y secretos

- Requisitos (versiones exactas al crear el scaffolding): .NET 10 SDK,
  Node LTS vigente, y base PostgreSQL en **Neon** (sin PostgreSQL local).
- Secretos **solo por variables de entorno**, nunca en el repo. Variables
  previstas:
  - `ConnectionStrings__BovedaWMS` — conexión a Neon.
  - `Jwt__SigningKey` — firma de JWT (en la spec-001).
  - `Authentication__Google__ClientId` / `__ClientSecret` — Google.
  - `Cors__Origenes__0`, `__1`, … — orígenes del frontend permitidos (CORS
    con credenciales y validación CSRF por `Origin`; por defecto
    `http://localhost:5173` y `http://127.0.0.1:5173`).
  - Frontend: `VITE_API_URL`, `VITE_GOOGLE_CLIENT_ID` (públicos).
- **Comandos reales** (base de arquitectura ya creada en `src/`):

  ```powershell
  # Backend (.NET 10) — API en http://localhost:5016 (/health)
  # Documentación interactiva (solo Development): http://localhost:5016/scalar/v1
  dotnet build src/backend/BovedaWMS.slnx
  dotnet run --project src/backend/BovedaWMS.Api/BovedaWMS.Api.csproj

  # Frontend (Node 22) — http://localhost:5173
  cd src/frontend
  npm install   # solo la primera vez
  npm run dev
  npm run build # verificación de tipos + build producción
  ```

- Migraciones EF (2026-12-20, 2026-12-21): `Inicial` (Identity, `empresas` sin
  semilla, `almacenes`, `zonas`, `ubicaciones`), `SesionDeslizante`
  (ADR-0007: elimina `sesiones_refresco`, crea `sesiones_usuario` y
  `sesiones_token`, y añade `empresas.minutos_inactividad_sesion`) y
  `CatalogoProductosYLotes` (spec-003: `productos` y `lotes` con sus índices
  únicos) y `LimpiezaAlmacenesYDireccionObligatoria` (enmienda spec-002
  2026-12-21: limpia `ubicaciones`, `zonas` y `almacenes` de desarrollo y
  pasa `almacenes.direccion` a NOT NULL) y `PedidosManualesYTrazabilidad`
  (spec-004: `clientes`, `pedidos`, `pedido_lineas` y
  `eventos_trazabilidad` con sus índices únicos); todos los ids son UUID v7
  generados en el dominio. Están
  **aplicadas en la Neon de desarrollo** (se reseteó el esquema public antes
  de `Inicial`, autorizado: se perdió todo dato previo). Los roles (5) ya no
  se siembran por migración: `RolSeederHostedService` los crea al arrancar la
  API si faltan, con UUID generados (ADR-0006). Para un entorno nuevo, con la
  cadena en `ConnectionStrings__BovedaWMS` y la herramienta local restaurada
  (`dotnet tool restore`):

  ```powershell
  dotnet tool run dotnet-ef database update `
    --project src/backend/BovedaWMS.Infrastructure/BovedaWMS.Infrastructure.csproj `
    --startup-project src/backend/BovedaWMS.Api/BovedaWMS.Api.csproj
  dotnet test tests/BovedaWMS.Tests/BovedaWMS.Tests.csproj
  ```

- La API **no arranca sin `Jwt__SigningKey`** (mín. 32 caracteres, solo por
  entorno): es intencional para no correr con una clave por defecto.

## Convenciones de documentación y nombres

- Documentación en español, concisa y enlazada entre carpetas.
- Archivos en minúsculas con guiones (`vision-y-alcance.md`); specs con el
  patrón `spec-NNN-nombre.md`; ADR con `ADR-NNNN-titulo-corto.md`.
- Identificadores de código en inglés (estándar .NET/React); textos de UI y
  documentación en español; tablas en `snake_case` plural.
- Las reglas de negocio se citan por código en specs e implementación
  (`R-01`…, ver `docs/business/ciclo-de-vida-y-reglas.md`).

## Pendiente de definir (tras el scaffolding)

- Entornos (dev/prod) y despliegue: proveedor y pipeline.
- Herramientas exactas de formato/lint y comandos locales.
- Observabilidad/logging transversal.
