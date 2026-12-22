# Ciclo de vida del pedido y reglas de negocio — BovedaWMS

Línea base acordada en la definición inicial (2026-12-17). Las specs citan
estas reglas por código (`R-NN`).

## Ciclo de vida del pedido

```text
Registrado → Validado → En preparación → Preparado
→ Asignado a transportista → Recogido / En ruta → Entregado
```

Salidas excepcionales: `Cancelado`, `Devuelto`, `Incidencia registrada`.

## Transiciones y actor autorizado

| Transición | Actor | Fase |
| --- | --- | --- |
| (inicio) → Registrado | Supervisor / Administrador | 1 |
| Registrado → Validado | Supervisor / Administrador | 1 |
| Validado → En preparación | Operario / Supervisor | 1 |
| En preparación → Preparado | Operario | 1 |
| Preparado → Asignado a transportista | Supervisor / Administrador | 2 (la asignación) |
| Asignado → Recogido | Transportista | 2 |
| Recogido → En ruta | Transportista | 2 |
| En ruta → Entregado | Transportista | 2 |
| → Cancelado (con motivo) | Supervisor / Administrador, solo hasta «Preparado» | 1 |
| → Devuelto / Incidencia | Supervisor; Transportista en Fase 2 | 1–2 |

En la Fase 1 (sin portales) las transiciones de transporte las registra el
personal interno en nombre del transportista cuando aplique entregar
seguimiento. El detalle fino por transición se completará en la spec de
cada funcionalidad.

## Reglas de negocio (línea base)

- **R-01 Trazabilidad inmutable.** Cada cambio de estado genera un evento de
  trazabilidad (usuario, fecha/hora, estado anterior y nuevo, nota opcional).
  Los eventos no se editan ni se borran; una corrección se registra como un
  nuevo evento.
- **R-02 Usuario identificado.** Ningún cambio de estado ni movimiento de
  inventario se registra sin un usuario autenticado.
- **R-03 Un almacén de origen.** Cada pedido pertenece a una empresa y sale
  de un único almacén de origen.
- **R-04 Líneas mínimas.** Un pedido tiene al menos una línea; cada línea
  indica un producto activo y una cantidad que cumple la configuración de
  la unidad de medida del producto en la empresa: cantidad ≥ cantidad
  mínima, múltiplo del incremento y con como máximo los decimales
  configurados (las unidades enteras no admiten decimales), además de
  mayor que cero. Al agrupar líneas repetidas se valida cada línea y el
  total resultante (ADR-0009, enmienda 2026-12-22 de spec-004).
- **R-05 Carga manual (MVP).** Los pedidos se cargan manualmente en Fase 1.
  La importación (CSV/Excel) llega en Fase 3.
- **R-06 Inventario solo por movimientos.** El stock solo cambia mediante
  movimientos de inventario (entrada, salida, ajuste) con motivo, usuario
  y fecha.
- **R-07 Stock por punto de almacenaje y lote.** Las existencias se
  controlan por producto + almacén + punto de almacenaje (tabla
  `ubicaciones`) + lote. El lote es opcional (con código y caducidad
  opcionales).
- **R-08 Visibilidad por rol.** El Cliente solo ve sus pedidos; el
  Transportista, solo los asignados; el personal interno, los de su empresa
  (ver `docs/product/usuarios-y-roles.md`).
- **R-09 Transiciones controladas.** Un pedido solo puede pasar a los
  estados definidos en la tabla anterior, y solo por el actor autorizado.
  Cancelar exige motivo y solo procede hasta el estado «Preparado».
- **R-10 Código de barras como dato.** El código de barras se guarda y puede
  buscarse, pero su lectura con lector es Fase 3.
- **R-11 Notificaciones diferidas.** El MVP no envía notificaciones; los
  eventos de trazabilidad son el punto de extensión para implementarlas en
  Fase 3 sin rehacer el diseño.
- **R-12 Aislamiento por empresa.** Ninguna consulta devuelve datos de otra
  empresa; toda operación se acota a la empresa del usuario (ADR-0003).
- **R-13 Primer usuario administrador.** Si no existe ningún usuario, la
  primera cuenta creada —por correo/contraseña o por Google— nace como
  Administrador **sin empresa**; antes de entrar al panel registra su empresa
  en el onboarding (RUC de 11 dígitos, dirección y razón social; ADR-0006).
  Después, no hay registro público: las cuentas las crea el Administrador
  (ADR-0002) y heredan su empresa.
