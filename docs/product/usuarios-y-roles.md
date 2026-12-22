# Usuarios y roles — BovedaWMS

## Perfiles

| Rol | Fase | Descripción |
| --- | --- | --- |
| Administrador | 1 en adelante | Administración total de su empresa: usuarios, almacenes, productos, pedidos e inventario |
| Supervisor logístico | 1 en adelante | Pedidos, validación, asignación a transportistas, cancelaciones e incidencias |
| Operario de almacén | 1 en adelante | Preparación de pedidos, inventario, puntos de almacenaje y despacho |
| Cliente | 2 | Consulta de solo lectura de sus propios pedidos y su historial |
| Transportista | 2 | Gestión de sus asignaciones: horarios, recogida, ruta, entrega e incidencias |

A futuro podrá existir un rol de plataforma (SuperAdmin) para operar varias
empresas; no forma parte del MVP.

## Matriz de permisos (línea base)

| Capacidad | Administrador | Supervisor | Operario | Cliente | Transportista |
| --- | --- | --- | --- | --- | --- |
| Usuarios y roles | Total | — | — | — | — |
| Almacenes, zonas / áreas, puntos de almacenaje | Total | Lectura | Lectura | — | — |
| Productos y lotes | Total | Lectura | Lectura | — | — |
| Inventario y movimientos | Total | Lectura | Registrar | — | — |
| Crear/editar pedidos | Total | Total | — | — | — |
| Cambiar estado del pedido | Total | Validar, asignar, cancelar | Preparar, dejar preparado | — | Recogido, en ruta, entregado |
| Asignar transportista | Total | Total | — | — | — |
| Ver pedidos | Todos (su empresa) | Todos (su empresa) | Los de su operación | Solo los suyos | Solo los asignados |
| Historial de trazabilidad | Total | Total | De sus pedidos | De sus pedidos | De los asignados |

## Reglas de acceso asociadas

- Ningún usuario accede a datos de otra empresa (ver ADR-0003).
- El Cliente nunca ve pedidos de otros clientes.
- El Transportista solo ve pedidos que tuvo o tiene asignados.
- Las cuentas internas las crea el Administrador; no hay registro público
  en el MVP, **excepto el bootstrap del primer usuario**, que nace como
  Administrador (ver ADR-0002, spec-001 y la regla R-13).
