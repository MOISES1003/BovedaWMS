# ADR-0003: Multi-almacén desde el inicio y diseño preparado para multi-empresa

- Estado: Aceptado
- Fecha: 2026-12-17

## Contexto

La operación inicial es propia, con **múltiples almacenes**. A futuro se
prevé que varias empresas operen cada una con sus almacenes, y que clientes
y transportistas accedan a ver el seguimiento de pedidos. Decidir el modelo
de aislamiento ahora evita una migración dolorosa después.

## Opciones consideradas

1. Sin empresa en el modelo: operar sobre almacenes directamente y añadir
   la empresa más tarde. Simple hoy; costoso mañana (empresa en todas las
   tablas y consultas).
2. **Empresa como raíz desde el inicio, con una sola empresa activa:**
   todas las entidades operativas pertenecen a una empresa; el primer
   Administrador la registra en el onboarding (ADR-0006), sin datos
   sembrados, y el resto del sistema no lo nota.

## Decisión

- Existe la entidad **Empresa** desde el primer modelo de datos.
- Todo dato operativo cuelga de una empresa: usuarios, clientes,
  transportistas, almacenes; cada pedido lleva empresa **y** almacén de
  origen (R-03).
- La operación es **multi-almacén desde el MVP**: inventario por almacén,
  zonas / áreas y puntos de almacenaje (tabla `ubicaciones`) por almacén.
  Cada almacén es una sede física con dirección propia.
- Toda query de aplicación filtra por la empresa del usuario (claim
  `empresaId` del JWT, ADR-0002) — *fail closed*: sin empresa resuelta, no
  hay datos (R-12). Una cuenta sin empresa recibe `403 EMPRESA_PENDIENTE`
  hasta completar el onboarding (ADR-0006).
- En el MVP solo estará activa la empresa inicial; el rol de plataforma
  (SuperAdmin) y la gestión de varias empresas llegan en Fase 3.
- Una única base PostgreSQL (Neon) con aislamiento lógico por empresa; sin
  bases por tenant en esta etapa.

## Consecuencias

- Positivo: multi-empresa futuro sin rehacer el modelo ni las consultas.
- Coste: incluir `EmpresaId` en entidades y filtros desde el primer día;
  disciplina obligatoria en cada nuevo módulo/spec.
- Riesgo controlado: si nunca hay segunda empresa, el coste se limita a un
  filtro constante.
