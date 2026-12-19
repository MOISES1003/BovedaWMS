# Glosario de negocio — BovedaWMS

Términos del dominio usados en la documentación y las especificaciones.
Si una definición cambia, se actualiza aquí y se revisan las specs afectadas.

| Término | Definición |
| --- | --- |
| Empresa | Organización dueña de la operación. Hoy existe una («Empresa Principal»); el sistema está diseñado para varias (ADR-0003) |
| Almacén | Instalación física desde la que se preparan y despachan pedidos. Una empresa tiene varios almacenes |
| Zona | División interna de un almacén (p. ej. recepción, picking, despacho) |
| Ubicación | Posición concreta dentro de una zona donde se guarda stock (p. ej. `A1-P2-N3`) |
| Producto | Artículo gestionado en inventario, identificado por SKU |
| SKU | Código interno único de un producto |
| Código de barras | Valor de código del producto como dato informativo/de búsqueda. Su lectura con lector queda para la Fase 3 |
| Lote | Agrupación de stock de un producto con código propio y caducidad opcional. El lote es opcional en esta fase |
| Inventario | Existencias por producto, almacén, ubicación y lote |
| Movimiento de inventario | Entrada, salida o ajuste de stock, siempre con motivo, usuario y fecha |
| Cliente | Persona o empresa destinataria de los pedidos. Puede tener cuenta de acceso en Fase 2 |
| Pedido | Solicitud de salida de productos para un cliente, desde un almacén de origen |
| Línea de pedido | Detalle de un pedido: producto y cantidad solicitada |
| Transportista | Persona o empresa que recoge y entrega pedidos. Puede ser externo |
| Asignación | Vínculo entre un pedido y un transportista, con fechas/franjas horarias programadas de recogida y entrega |
| Estado del pedido | Paso del ciclo de vida en el que se encuentra un pedido (ver ciclo-de-vida-y-reglas.md) |
| Evento de trazabilidad | Registro inmutable de un cambio de estado: quién, cuándo, estado anterior y nuevo, nota opcional |
| Incidencia | Problema registrado sobre un pedido (retraso, daño, dirección incorrecta…), con estado y resolución |
