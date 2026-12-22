# ADR-0006: Identificadores UUID v7 autogenerados y onboarding de la empresa

- Estado: Aceptado
- Fecha: 2026-12-20

## Contexto

La implementación inicial usaba UUID como PK en todas las tablas, pero
sembraba datos fijos: la empresa «Empresa Principal» y los roles con GUIDs
escritos a mano en la migración. El responsable del proyecto rechaza los
datos de negocio hardcodeados y pide que:

- los UUID se generen automáticamente (nunca a mano);
- la empresa no exista hasta que el primer Administrador la registre;
- la configuración/edición posterior de la empresa sea una spec aparte;
- el catálogo de roles siga disponible desde el arranque.

Se evaluó también la alternativa de PK entera + UUID público solo en tablas
expuestas. Se descartó para evitar una columna extra y traducciones en cada
petición: el UUID es el identificador único de la API y de la base.

## Decisión

1. **PK `uuid` en todas las tablas**, generada en el dominio con UUID v7
   (`Guid.CreateVersion7()` centralizado en `Identificador.Nuevo()`), que es
   ordenable en el tiempo. Ningún id se escribe a mano en código, migraciones
   ni configuración de EF (`HasData` prohibido para datos de negocio).
2. **Sin semillas de negocio.** Ni empresas, ni almacenes, ni usuarios
   iniciales. Las migraciones solo crean esquema.
3. **Único dato garantizado al arranque: el catálogo de roles** (los 5 roles
   de `usuarios-y-roles.md`). Un `IHostedService` (`RolSeederHostedService`)
   crea los que falten por nombre, con UUID generados. No se ejecuta en
   diseño/migraciones.
4. **Empresa configurable en onboarding.** El primer usuario (bootstrap,
   R-13) nace Administrador **sin empresa** (`usuarios.empresa_id` nullable).
   Después del login, antes de montar el shell interno, el frontend exige
   registrar la empresa (`POST /api/v1/empresa`) con razón social, RUC de 11
   dígitos único, dirección y teléfono/email opcionales.
5. **Aislamiento R-12 fail closed.** Mientras no haya empresa, el JWT omite el
   claim `empresaId` y los endpoints internos responden
   `403 EMPRESA_PENDIENTE`. Tras el onboarding la sesión se renueva (sin
   re-login) y el token ya incluye `empresaId`.
6. Los usuarios que crea el Administrador heredan su empresa; no se elige
   empresa en el alta.
7. La edición/configuración de la empresa y la gestión multi-empresa quedan
   fuera de este cambio (spec futura / Fase 3). El contrato funcional del
   alta de empresa se detalla en `specs/spec-009-empresa-y-onboarding.md`.

## Consecuencias

- Positivo: la base arranca vacía; cada empresa nace de un formulario real;
  los ids son únicos, opacos y no enumerables; los UUID v7 mejoran la
  localidad de índice.
- Coste: el bootstrap y el login deben distinguir cuentas con y sin empresa
  (`empresaPendiente`), y el onboarding necesita un endpoint y una pantalla;
  la sesión se renueva al terminar el onboarding.
- Evolución: cualquier tabla/catálogo nuevo que necesite valores iniciales
  debe hacerlo por flujo de usuario o por un seeder idempotente justificado,
  nunca con `HasData` de negocio.
