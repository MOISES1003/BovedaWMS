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

- Aprobación de ADR-0004 y ADR-0005 (requisitos para el primer código,
  junto con la spec-001 aprobada).
- Entornos, despliegue y observabilidad (logging, errores).
- Estrategia de pruebas (detalle inicial en `../development/README.md`).

Ver el detalle en [`../architecture/README.md`](../architecture/README.md).
