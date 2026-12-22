# ADR-0008: Downshift para selects autocompletados

- Estado: Aceptado
- Fecha: 2026-12-22

## Contexto

El alcance ampliado de la spec-004 exige que **todos** los selects del
frontend (formularios, filtros y listas cortas) permitan escribir para
filtrar y elegir con teclado, de forma accesible y consistente. Hasta ahora
las pantallas usan `<select>` nativos y un buscador de productos propio con
dropdown manual (`BuscadorProducto`). Mantener ese patrón obliga a
reinventar navegación con flechas, `aria-*`, resaltado y cierre fuera en
cada pantalla y produce comportamientos distintos entre formularios.

## Opciones consideradas

1. **Downshift (`downshift`):** hooks sin estilos ni componentes visuales
   impuestos (`useCombobox`, `useSelect`), con navegación por teclado y
   atributos ARIA resueltos; se integra con Tailwind y con los componentes
   propios del proyecto.
2. `<datalist>` nativo: cero dependencias, pero el aspecto y el
   comportamiento cambian entre navegadores, no permite controlar estados
   vacíos/error y es limitado en móvil.
3. Librería de selects completa (React Select, Radix Select): pesadas para
   el caso corto y con estilos propios que chocan con el diseño acordado.
4. Seguir con el dropdown manual: sin dependencias nuevas, pero más código
   duplicado y accesibilidad desigual.

## Decisión

1. Se añade **`downshift`** como dependencia del frontend (ADR-0005 se
   mantiene; Downshift no es un framework UI: solo resuelve el
   comportamiento accesible de combobox).
2. Se crea un componente reutilizable `SelectAutocomplete`
   (`src/frontend/src/components/ui/SelectAutocomplete.tsx`) basado en
   `useCombobox` de Downshift, con etiqueta, placeholder, opciones
   etiquetadas, estado vacío/cargando, filtrado por texto y limpieza.
3. **Todos los selects** del frontend migran a `SelectAutocomplete`,
   incluidos los filtros de listados y los selects de pocas opciones.
   El buscador de productos (`BuscadorProducto`) también usa Downshift
   (`useCombobox`) para mantener una única interacción y accesibilidad.
4. Los datos de opciones siguen viniendo de la API (catálogos de la
   empresa); no se introduce lógica de negocio en el componente.

## Consecuencias

- Positivo: una sola interacción de selección en toda la aplicación,
  accesible con teclado y compatible con búsqueda incremental.
- Coste: una dependencia más en el frontend y una migración inicial de
  todas las pantallas con selects.
- Riesgo: el comportamiento controlado de `useCombobox` (texto visible vs.
  valor seleccionado) debe cuidarse en filtros que admiten vacío; se cubre
  con un componente único y pruebas manuales en navegador.
- Referencias: ADR-0005, spec-002 (enmienda 2026-12-22), spec-004
  (enmienda 2026-12-22), `diseno-interfaz.md`, `estructura-frontend.md`.
