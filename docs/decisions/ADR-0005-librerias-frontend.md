# ADR-0005: Librerías frontend mínimas y componentes propios

- Estado: Aceptado
- Fecha: 2026-12-17

## Contexto

El stack frontend está decidido (React + TypeScript + Vite, ADR-0001), pero
no qué librerías lo acompañan. Es un proyecto personal con un solo
desarrollador: cada dependencia es mantenimiento futuro, así que se propone
el conjunto mínimo que cubre ruteo, datos del servidor, formularios e
interfaz, alineado con `docs/architecture/estructura-frontend.md`.

## Opciones consideradas

1. **Conjunto mínimo moderno:** React Router + TanStack Query + `fetch`
   propio + React Hook Form/Zod + Tailwind CSS con componentes propios
   sobre primitivos Radix.
2. Framework UI completo (MUI o Ant Design): rápido para tablas/formularios,
   pero pesado, con estética muy marcada y mucho CSS ajeno que aprender.
3. Cero librerías (todo a mano): mínimo mantenimiento externo, máximo
   trabajo propio en ruteo, caché de servidor y accesibilidad.

## Decisión propuesta

- **React Router** para rutas y guardas por rol.
- **TanStack Query** para estado del servidor (caché y reintentos; no
  reintenta 401/403).
- **HTTP con `fetch` nativo** envuelto en `lib/api.ts` (`credentials:
  'include'`, errores `ProblemDetails` tipados y aviso de expiración/401).
  Matización 2026-12-20 (ADR-0007): ya no gestiona JWT en memoria ni hace
  refresh; la sesión viaja en cookie `HttpOnly` y la renueva el backend.
- **React Hook Form + Zod** solo en formularios con validación relevante.
- **Tailwind CSS + componentes propios** sobre primitivos Radix (accesibles)
  para los componentes base de `diseno-interfaz.md`.
- **SweetAlert2** para alertas centradas tipo SweetAlert (confirmar
  acciones destructivas/irreversibles y avisos puntuales), según los
  patrones de `diseno-interfaz.md`; los formularios siguen yendo en
  drawer lateral.
- **Downshift** (`downshift`, añadido 2026-12-22 por ADR-0008) para el
  componente propio `SelectAutocomplete` que sustituye a todos los
  `<select>` nativos y al buscador de productos.

Ninguna dependencia se instala hasta aprobar este ADR y la spec que la
introduce (normalmente la spec-001 para ruteo/cliente HTTP).

## Consecuencias

- Positivo: pocas dependencias, cada una con responsabilidad única;
  componentes visuales propios reutilizables entre módulos.
- Coste: hay que construir y mantener los componentes base (tabla, drawer,
  badge…) en lugar de traerlos hechos.
- Riesgo: si el alcance visual crece, reevaluar con un ADR que reemplace a
  este; no mezclar dos frameworks UI.
