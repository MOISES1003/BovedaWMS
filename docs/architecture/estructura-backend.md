# Estructura del backend — BovedaWMS

Detalle técnico de la propuesta del ADR-0004 (estado **Propuesto**; se
aprueba antes del primer scaffolding). Complementa a
[`modulos.md`](modulos.md).

## Solución y proyectos

```text
src/backend/
  BovedaWMS.slnx
  BovedaWMS.Api/             ← HTTP: controllers, auth, Program.cs (composition root)
  BovedaWMS.Application/     ← casos de uso por módulo (servicios)
  BovedaWMS.Domain/          ← entidades, agregados y reglas puras
  BovedaWMS.Infrastructure/  ← EF Core/Npgsql, Identity, validación Google
```

## Reglas de dependencias (Clean Architecture)

```text
Api ──► Application ──► Domain ◄── Infrastructure
              ▲                          │
              └──── interfaces ◄─────────┘
```

- `Domain` no referencia a nadie: entidades y reglas sin EF ni HTTP.
- `Application` define interfaces (p. ej. `IInventarioService` para otros
  módulos, `IJwtTokenService`) y contiene los servicios por módulo.
- `Infrastructure` implementa las interfaces: persistencia, Identity,
  verificación del token de Google, sesión deslizante (hash del `jti` y
  control de inactividad, ADR-0007).
- `Api` solo traduce HTTP ↔ casos de uso: controllers finos, sin lógica.
- Proyectos por capa (no por módulo) por simplicidad de proyecto personal;
  los módulos viven como **carpetas** simétricas en cada capa:

```text
Application/
  Identidad/       Pedidos/
  Almacen/         Trazabilidad/
  Catalogo/        Transporte/
  Inventario/
```

## Organización interna por módulo

| Carpeta | Contenido |
| --- | --- |
| `Domain/<Modulo>/` | Entidades y agregados (p. ej. `Pedido` con método de transición que valida R-09), enums de estado como texto |
| `Application/<Modulo>/` | Servicios (`PedidosService`), DTOs (`PedidoDto`, `CrearPedidoRequest`), interfaces públicas para otros módulos |
| `Infrastructure/Persistencia/<Modulo>/` | `IEntityTypeConfiguration<T>` por entidad: tabla `snake_case`, FKs, únicos, CHECKs |
| `Api/Controllers/<Modulo>/` | Un controller por recurso; recibe, llama al servicio, devuelve DTOs |

- Una sola `BovedaWMSDbContext` (Neon único) que incluye Identity; las
  configuraciones por módulo se registran desde sus carpetas.
- Migraciones EF Core en `Infrastructure/Persistencia/Migrations`.
- Sin MediatR ni librerías de validación al inicio: servicios explícitos y
  validación en el servicio de aplicación (DTOs anotados donde baste).
  Se reevalúa solo si el código lo pide.

## Transversal

- **Errores de dominio:** excepciones propias por regla (p. ej.
  `TransicionNoPermitidaException`) mapeadas en `Api` a `ProblemDetails`.
- **Trazabilidad:** el servicio de Pedidos abre una transacción, aplica la
  transición (regla R-09) y registra el evento (R-01) antes de confirmar.
- **Empresa (R-12):** cada servicio recibe el `empresaId` del usuario
  autenticado y toda consulta lo aplica; sin empresa → error, nunca datos.
- **Logging:** niveles y destino se fijan junto con entornos/despliegue
  (pendiente en `docs/development/`).
