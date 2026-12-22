# Decisiones arquitectónicas (ADR) — BovedaWMS

Los ADR (Architecture Decision Records) registran las decisiones
arquitectónicas del proyecto, su contexto y su justificación. Ninguna
decisión nueva se aplica sin estar registrada aquí.

## Índice

| ADR | Título | Estado |
| --- | --- | --- |
| [ADR-0001](ADR-0001-stack-y-arquitectura.md) | Stack tecnológico y arquitectura general | Aceptado |
| [ADR-0002](ADR-0002-autenticacion-google-correo-jwt.md) | Autenticación dual Google + correo/contraseña con JWT | Aceptado |
| [ADR-0003](ADR-0003-multi-empresa-multi-almacen.md) | Multi-almacén desde el inicio, preparado para multi-empresa | Aceptado |
| [ADR-0004](ADR-0004-estructura-proyecto-y-modulos.md) | Estructura de proyectos backend/frontend y módulos | Aceptado |
| [ADR-0005](ADR-0005-librerias-frontend.md) | Librerías frontend mínimas y componentes propios | Aceptado |
| [ADR-0006](ADR-0006-identificadores-uuid-y-onboarding-empresa.md) | UUID v7 autogenerados y onboarding de la empresa | Aceptado |
| [ADR-0007](ADR-0007-sesion-deslizante-sin-refresh.md) | Sesión deslizante en cookie HttpOnly sin refresh token | Aceptado |
| [ADR-0008](ADR-0008-downshift-selects-autocompletados.md) | Downshift para selects autocompletados | Aceptado |
| [ADR-0009](ADR-0009-unidades-medida-maestras-y-empresa.md) | Unidades de medida maestras globales y configuración por empresa | Aceptado |

## Estados posibles

- **Propuesto**: redactado, pendiente de aprobación. No se aplica todavía.
- **Aceptado**: aprobado y vigente.
- **Reemplazado**: sustituido por un ADR posterior (indicar cuál).
- **Rechazado**: evaluado y descartado (conserva su justificación).

## Plantilla para nuevos ADR

Crear un archivo `ADR-NNNN-titulo-corto.md` con esta estructura:

```markdown
# ADR-NNNN: Título

- Estado: Propuesto
- Fecha: YYYY-MM-DD

## Contexto

Qué problema hay que decidir y qué factores influyen.

## Opciones consideradas

Alternativas evaluadas y sus ventajas e inconvenientes.

## Decisión

Propuesta o decisión adoptada.

## Consecuencias

Efectos positivos, negativos y trabajo futuro que implica.
```

## Decisiones pendientes

Los ADR vigentes y su estado están en el índice superior. Pendiente de
decidir y registrar (si aplica) más adelante:

- Edición/configuración de la empresa tras el onboarding (spec futura) y
  gestión multi-empresa activa con SuperAdmin (Fase 3).
- Entornos (dev/prod), despliegue y observabilidad (logging, errores).
- Herramientas exactas de formato/lint y estrategia de pruebas detallada
  (detalle inicial en `../development/README.md`).

Ver el detalle en [`../architecture/README.md`](../architecture/README.md).
