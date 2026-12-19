# Reglas y procesos de negocio — BovedaWMS

## Propósito

Esta carpeta recoge las reglas de negocio y los procesos de BovedaWMS. Es la
fuente de verdad del negocio junto con las especificaciones de `specs/`.

## Documentos

| Documento | Contenido |
| --- | --- |
| [`glosario.md`](glosario.md) | Definiciones de los términos del dominio |
| [`ciclo-de-vida-y-reglas.md`](ciclo-de-vida-y-reglas.md) | Ciclo de vida del pedido, quién puede mover cada estado y reglas numeradas (R-01…) |

## Estado actual

Línea base acordada en la fase de definición (2026-12-17), previa al código.
Es un proyecto personal sin operativa real consolidada: estas reglas se
revisarán y ajustarán con el uso, registrando cada cambio aquí y en la spec
correspondiente. Lo no contemplado se trata como pendiente, no se inventa
durante la implementación.

## Cómo registrar reglas nuevas

1. Describir la regla o el proceso en un documento de esta carpeta o en la
   spec de la funcionalidad correspondiente (`specs/`).
2. Asignarle un código `R-NN` si es una regla del ciclo de vida o transversal.
3. Indicar su origen (decisión del responsable del proyecto) y fecha.
4. Marcar como «pendiente» todo lo que aún no esté aprobado; no implementar
   reglas no aprobadas.
