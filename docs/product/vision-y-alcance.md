# Visión, objetivos, alcance y usuarios — BovedaWMS

## Visión

BovedaWMS es una plataforma web de logística interna para gestionar pedidos
en una operación con múltiples almacenes, con trazabilidad completa de cada
pedido: quién lo registró, en qué almacén se preparó, quién lo transporta y
cuándo se entrega. El diseño permitirá evolucionar a varias empresas y dar
visibilidad a clientes y transportistas.

## Contexto

- Proyecto personal, en fase de definición documental previa al código.
- La operación inicial es **propia** (no se prestan servicios a terceros),
  con **múltiples almacenes**.
- Todavía no existe una operativa real de negocio detallada: las reglas de
  `docs/business/` son la línea base acordada y se ajustarán con el uso.

## Objetivo general

Registrar y seguir pedidos cargados manualmente con trazabilidad total,
desde su registro hasta la entrega.

## Objetivos específicos

1. Operar con múltiples almacenes, zonas / áreas, puntos de almacenaje y
   lotes desde el MVP.
2. Que todo cambio de estado de un pedido quede auditado (quién/cuándo).
3. Dejar el sistema preparado para portales de cliente y transportista,
   notificaciones y operación multi-empresa.

## Alcance

### Fase 1 — MVP interno

- Autenticación con Google y con correo/contraseña, mediante JWT
  (ver ADR-0002).
- Productos, almacenes, zonas / áreas, puntos de almacenaje y lotes.
- Pedidos cargados manualmente, con líneas.
- Ciclo de estados y trazabilidad completa.
- Inventario básico por movimientos.

### Fase 2 — Portales externos

- Cliente: consulta de solo lectura de sus pedidos y su historial.
- Transportista: asignaciones, horarios programados y registro de
  recogida/entrega e incidencias.

### Fase 3 — Ampliación

- Notificaciones (correo, etc.).
- Importación de pedidos (CSV/Excel).
- Rutas multi-parada para transportistas.
- Lectura de códigos de barras con lector (hoy el código es solo un dato).
- Multi-empresa activo (varias empresas con varios almacenes).

### Fuera del alcance

- Usar Next.js como framework principal.
- Integrar inteligencia artificial dentro del producto.
- Implementar funcionalidades sin spec aprobada.

## Supuestos por defecto adoptados

- Una única empresa inicial registrada por el primer Administrador en el
  onboarding (sin datos sembrados), con varios almacenes; el modelo ya nace
  preparado para multi-empresa (ver ADR-0003 y ADR-0006).
- Un cliente puede ser una persona o una empresa (campo de tipo).
- Un transportista puede ser una persona o una empresa externa; el vehículo
  es un dato opcional.
- Las cuentas internas las crea el Administrador; no hay registro público.

## Usuarios

Los perfiles y permisos están en
[`usuarios-y-roles.md`](usuarios-y-roles.md).
