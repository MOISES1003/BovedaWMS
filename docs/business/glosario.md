# Glosario de negocio — BovedaWMS

Términos del dominio usados en la documentación y las especificaciones.
Si una definición cambia, se actualiza aquí y se revisan las specs afectadas.

| Término | Definición |
| --- | --- |
| Empresa | Organización dueña de la operación. Se registra en el onboarding del primer Administrador (razón social, RUC, dirección); el sistema está diseñado para varias (ADR-0003, ADR-0006) |
| Almacén | Sede física de la empresa desde la que se preparan y despachan pedidos (p. ej. Almacén Lima, Almacén Huánuco). Tiene su propia dirección obligatoria, que no hereda de la empresa |
| Dirección | Texto libre que indica dónde queda físicamente una sede (jirón, avenida, urbanización, distrito, ciudad). `empresas.direccion` y `almacenes.direccion` son independientes |
| Taxonomía | Catálogo lógico de la empresa con sus zonas y puntos de almacenaje; se define una vez y cada almacén elige de él (`docs/architecture/taxonomia.md`) |
| Zona de taxonomía | Nombre lógico de una zona / área de la empresa (p. ej. Recepción, Picking, Despacho), único por empresa. Tabla `taxonomia_zonas` |
| Punto de taxonomía | Punto de almacenaje lógico de la empresa, identificado por código normalizado a mayúsculas (p. ej. `A1-P2-N3`); puede pertenecer a varias zonas de taxonomía. Tabla `taxonomia_puntos` |
| Zona / área | División física interna de un almacén (p. ej. recepción, picking, despacho); referencia una zona de taxonomía de la empresa. Tabla `zonas` |
| Punto de almacenaje | Posición concreta dentro de una zona / área donde se guarda stock (p. ej. `A1-P2-N3`); referencia un punto de taxonomía asignado a la zona de taxonomía. Tabla `ubicaciones` |
| Unidad de medida | Unidad en la que se expresa la cantidad de un producto; catálogo maestro global (`unidades_medida`) y configuración por empresa (`empresa_unidades_medida`) con decimales, cantidad mínima e incremento (ADR-0009) |
| Producto | Artículo gestionado en inventario, identificado por SKU |
| SKU | Código interno único de un producto |
| Código de barras | Valor de código del producto como dato informativo/de búsqueda. Su lectura con lector queda para la Fase 3 |
| Lote | Agrupación de stock de un producto con código propio y caducidad opcional. El lote es opcional en esta fase |
| Inventario | Existencias por producto, almacén, punto de almacenaje y lote |
| Movimiento de inventario | Entrada, salida o ajuste de stock, siempre con motivo, usuario y fecha |
| Cliente | Persona o empresa destinataria de los pedidos. Puede tener cuenta de acceso en Fase 2 |
| Pedido | Solicitud de salida de productos para un cliente, desde un almacén de origen |
| Línea de pedido | Detalle de un pedido: producto y cantidad solicitada |
| Transportista | Persona o empresa que recoge y entrega pedidos. Puede ser externo |
| Asignación | Vínculo entre un pedido y un transportista, con fechas/franjas horarias programadas de recogida y entrega |
| Estado del pedido | Paso del ciclo de vida en el que se encuentra un pedido (ver ciclo-de-vida-y-reglas.md) |
| Evento de trazabilidad | Registro inmutable de un cambio de estado: quién, cuándo, estado anterior y nuevo, nota opcional |
| Incidencia | Problema registrado sobre un pedido (retraso, daño, dirección incorrecta…), con estado y resolución |
