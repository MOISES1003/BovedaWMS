---
name: Frontend Design
description: Diseñar e implementar pantallas e interfaces del frontend de BovedaWMS (React/TypeScript). Usar solo en tareas de interfaz de usuario, UX, componentes visuales, formularios, modales/drawers y estilos. No usar en backend, base de datos, reglas de negocio ni documentación.
---

# Frontend Design — BovedaWMS

Skill de diseño de interfaz para las tareas de frontend del proyecto.
Aplica **solo** cuando la tarea toca pantallas, componentes, estilos o
experiencia de usuario. En backend, persistencia, reglas de negocio o
documentación no se invoca ni se sigue.

## Fuentes del proyecto (leer siempre antes de diseñar)

1. La sección «Diseño de la solución» de la spec de la funcionalidad.
2. `docs/architecture/diseno-interfaz.md` — pantallas, principios y
   colores de estado.
3. `docs/architecture/estructura-frontend.md` — estructura de carpetas,
   componentes compartidos y librerías aprobadas (ADR-0005).
4. `docs/product/usuarios-y-roles.md` — qué ve cada rol.

Si algo de lo anterior contradice esta skill, manda la documentación del
proyecto y se reporta la discrepancia en vez de improvisar.

## Principios de diseño

- **Moderno, intuitivo y rápido:** herramienta operativa; el usuario debe
  completar su tarea en pocos pasos y sin aprender la pantalla.
- **Pocos pasos:** valores por defecto sensatos, selects con búsqueda,
  autocompletado desde la API; nada de wizards largos salvo el alta de
  pedido (pantalla única con líneas dinámicas).
- **Consistencia:** reutilizar los componentes compartidos (`AppShell`,
  tablas, `StatusBadge`, `Timeline`, drawers de formulario) antes de
  crear variantes nuevas.
- **Estado visible siempre:** el estado del pedido (color según
  `diseno-interfaz.md`) se ve en listas y detalle sin abrir nada extra.
- **Feedback inmediato:** guardados con toast de éxito; errores de campo
  junto al campo; nunca pantallas en blanco ni esperas sin indicador.

## Patrones obligatorios

### Drawer lateral (default para formularios)

- Altas, ediciones y formularios cortos van en **drawer lateral** desde la
  derecha (no modal central), para no perder el contexto de la lista.
- El modal central queda solo para contenido breve y transaccional.
- Cerrar con `Esc`/botón conserva lo tecleado solo si la spec lo permite.

### Alertas tipo SweetAlert (centradas)

- Confirmaciones destructivas o irreversibles (desactivar, cancelar
  pedido, entregar): alerta centrada estilo SweetAlert — título claro,
  icono, texto de consecuencia, botones «Cancelar» / acción en rojo u
  otro color semántico, foco inicial en la opción segura.
- Éxito/error de una acción: toast breve o alerta tipo SweetAlert según
  la spec; los errores de validación de formulario van inline, no en alerta.
- Nunca `window.alert/confirm` nativos.

### Formularios

- Etiqueta visible por campo, ayuda mínima debajo, error junto al campo.
- Confirmar solo cuando hay riesgo; el resto guarda directo (pocos pasos).
- Botón primario fijo al pie del drawer en formularios largos.

## Accesibilidad y responsive

- Foco visible, labels asociados, contraste suficiente, navegación con
  teclado en tablas y drawers (trampa de foco al abrir).
- Escritorio primero para el personal interno; el panel del transportista
  y el portal del cliente deben ser cómodos en móvil (botones grandes).

## Límites

- No añadir librerías de UI ni iconos fuera de ADR-0005/spec aprobada.
- No inventar pantallas, textos legales ni flujos no descritos en la spec.
- No usar esta skill para decidir reglas de negocio, endpoints o schema:
  eso vive en `docs/business/`, `docs/architecture/` y las specs.

## Al terminar una pantalla

1. Verificar contra los CA de la spec que tocan interfaz.
2. Revisar: ¿se llega en pocos pasos?, ¿el estado se entiende a primera
   vista?, ¿drawer lateral donde toca?, ¿alertas solo donde toca?
3. Si un patrón nuevo hizo falta, proponerlo antes en
   `docs/architecture/diseno-interfaz.md` (cambio de diseño = cambio doc).
