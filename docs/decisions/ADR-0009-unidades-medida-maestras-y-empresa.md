# ADR-0009: Unidades de medida maestras globales y configuración por empresa

- Estado: Aceptado
- Fecha: 2026-12-22

## Contexto

La spec-003 guardaba la unidad de medida de cada producto como texto libre
(`productos.unidad_medida`). En la práctica eso produce duplicados y
variantes (`KG`, `kg`, `Kgs`), impide validar cantidades contra la unidad y
no permite configurar por empresa cuántos decimales acepta una unidad, cuál
es la cantidad mínima ni de cuánto en cuánto se incrementa.

La operación necesita:

- un catálogo **maestro global** de unidades con código, nombre, guía de
  uso y valores recomendados;
- una **configuración por empresa** que decida qué unidades usa y con qué
  decimales (máximo 3; las unidades enteras no admiten decimales), cantidad
  mínima e incremento;
- que el producto seleccione una unidad configurada por su empresa (sin
  texto libre);
- que el alta de pedidos valide cada línea (R-04) contra la unidad del
  producto.

## Opciones consideradas

1. **Catálogo maestro global + configuración por empresa**
   (`unidades_medida` y `empresa_unidades_medida`): una sola fuente de
   códigos y descripciones, valores recomendados reutilizables y ajuste
   fino por empresa. Coste: dos tablas y una selección obligatoria en el
   onboarding.
2. Texto libre normalizado en `productos`: mínimo cambio, pero no resuelve
   la configuración de decimales/mínimos/incrementos ni evita variantes.
3. Unidades por empresa sin catálogo maestro: cada empresa define sus
   códigos desde cero; se pierde la guía de uso y los valores recomendados
   compartidos.

## Decisión

1. **Catálogo maestro global `unidades_medida`**: `codigo` único
   (normalizado a mayúsculas), `nombre`, `descripcion` (guía de uso),
   `admite_decimales` (bool), y valores recomendados `decimales_sugeridos`
   (0–3), `cantidad_minima_sugerida` e `incremento_sugerido`.
   Se garantiza al arrancar la API con un `IHostedService` por código, con
   **UUID v7 generados** (`Identificador.Nuevo()`), sin `HasData`
   (amplía la garantía de arranque de ADR-0006: roles + unidades maestras).
2. **Configuración por empresa `empresa_unidades_medida`**:
   `(empresa_id, unidad_medida_id)` único, con `decimales` (0–3),
   `cantidad_minima` (> 0), `incremento` (> 0) y `activo`.
   - `admite_decimales = false` obliga `decimales = 0` y valores enteros.
   - `cantidad_minima` e `incremento` no pueden tener más decimales que
     `decimales`.
   - Baja lógica con `activo = false`; no se desactiva una unidad usada por
     productos activos.
3. **Producto**: sustituye `productos.unidad_medida` (texto) por
   `unidad_medida_id` FK a `unidades_medida`; debe corresponder a una
   unidad configurada y activa en la empresa del producto. Los DTO de
   producto exponen el código de unidad y la configuración vigente
   (`decimales`, `cantidadMinima`, `incremento`) para validaciones y UI.
4. **Onboarding de empresa (spec-009)**: `POST /api/v1/empresa` exige
   seleccionar al menos una unidad de medida con su configuración inicial;
   no se asume ninguna por defecto. El frontend parte de los valores
   recomendados del catálogo maestro y permite ajustarlos.
5. **R-04 se amplía**: cada línea de pedido valida cantidad > 0, cantidad
   mínima, incremento y máximo de decimales según la configuración de la
   unidad del producto en la empresa, además de producto activo.

## Consecuencias

- Positivo: unidad consistente en todo el sistema; cantidades de pedido
  validadas contra la unidad; onboarding explícito de unidades.
- Coste: dos tablas nuevas, migración que reemplaza el texto de unidad en
  `productos`, pantalla de administración de unidades y paso adicional en
  el onboarding; los datos de desarrollo se limpian (autorizado) porque
  el texto libre previo no se migra automáticamente.
- Riesgo: si una empresa necesita una unidad que no está en el maestro, se
  ampliará el catálogo maestro en una spec futura (no se crean unidades
  sueltas por empresa en esta fase).
- Referencias: ADR-0006, spec-003 (enmienda 2026-12-22), spec-004
  (enmienda 2026-12-22), spec-009 (enmienda 2026-12-22),
  `ciclo-de-vida-y-reglas.md` (R-04), `modelo-de-datos.md`, `api-rest.md`.
