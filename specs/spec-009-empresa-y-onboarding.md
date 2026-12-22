# Spec 009: Empresa y onboarding

- Estado: En revisión
- Fecha: 2026-12-20 (implementada al aplicar ADR-0006; pendiente de
  revisión del responsable para marcarla como Aprobada; enmienda 2026-12-20:
  ADR-0007, configuración de inactividad de sesión en la empresa; enmienda
  2026-12-22: selección de unidades de medida en el onboarding y catálogo
  maestro al arranque, ADR-0009)

## Contexto y problema

El modelo multi-empresa (ADR-0003) nace con la empresa como raíz, pero la
primera implementación la sembraba como «Empresa Principal» con GUIDs fijos.
ADR-0006 prohíbe esas semillas: los ids son UUID v7 autogenerados y ningún
dato de negocio se crea por migración. La empresa pasa a ser un dato que el
primer Administrador registra tras el login, antes de operar almacenes. Su
entidad, contrato de alta, validaciones y pantalla merecen una spec propia
que respalden el código y los documentos que la referencian.

## Objetivo comprobable

Un Administrador recién creado por el bootstrap (sin empresa) registra su
empresa —razón social, RUC de 11 dígitos único, dirección y contacto
opcional— en una pantalla obligatoria antes de entrar al shell interno; el
sistema rechaza datos inválidos, RUC duplicado y un segundo alta de la
misma cuenta; tras registrar la empresa, la sesión renovada incluye
`empresaId` y los endpoints internos responden 200. Una base nueva
migrada tiene 0 empresas.

## Alcance y «no tocar»

- Incluye:
  - Entidad `empresas` con `nombre` (razón social), `ruc`, `direccion`,
    `telefono` y `email` opcionales, `minutos_inactividad_sesion` (default
    60, rango 5–1440; ADR-0007), `activo`.
  - `POST /api/v1/empresa`: alta de la empresa del Administrador
    autenticado que aún no tiene.
  - `GET /api/v1/empresa/actual` con todos los datos de la empresa,
    incluido `minutosInactividadSesion`.
  - `PUT /api/v1/empresa/actual/sesion`: el Administrador configura los
    minutos de inactividad que cierran las sesiones de la empresa
    (ADR-0007).
  - Sesión y DTO con `empresaPendiente` y `empresaId` nullable; claim
    `empresaId` condicional en el JWT; reemisión del JWT de la sesión actual
    tras el alta (sin re-login) y cookie `boveda_sesion` deslizante.
  - Pantalla de onboarding, guarda que bloquea el shell y actualización de
    sesión sin re-login tras el alta; pantalla de configuración de sesión.
  - Tests de servicio/integración y migración sin `HasData` para empresas.
- No incluye:
  - Edición general de los datos de la empresa tras el onboarding (razón
    social, RUC, dirección, contacto): **pendiente** (spec futura). La
    pantalla de configuración de la empresa incluirá la edición de su
    dirección propia, independiente de la de cada almacén. Por ahora solo
    se configura la inactividad de sesión.
  - Gestión multi-empresa activa con SuperAdmin (Fase 3, ADR-0003).
  - Validación del RUC contra SUNAT ni dígito verificador: pendiente de
    definición.
  - Logo, datos de facturación o múltiples direcciones.
- No tocar:
  - Reglas de autenticación (spec-001), salvo el claim condicional, los
    campos de sesión acordados en ADR-0006 y la sesión deslizante/inactividad
    de ADR-0007.
  - Estructura física de almacenes, zonas / áreas y puntos de almacenaje
    (spec-002).
  - Reglas R-12/R-13 ni el stack.

## Reglas y contratos

- R-13: el primer usuario nace Administrador **sin empresa**; la empresa se
  crea en el onboarding.
- R-12: sin empresa resuelta no se devuelve ningún dato interno; los
  endpoints internos responden `403` con `code: EMPRESA_PENDIENTE`.
- Una sola empresa por cuenta en esta fase: si el usuario ya tiene
  `empresa_id`, `POST /api/v1/empresa` responde `409`
  (`EMPRESA_YA_REGISTRADA`).
- Validaciones (`400 EMPRESA_DATOS_INVALIDOS`): `nombre` obligatorio
  (máx. 200), `ruc` exactamente 11 dígitos, `direccion` obligatoria
  (máx. 300), `telefono` opcional (máx. 30), `email` opcional (máx. 200)
  con formato válido. Se aplica `trim`; opcionales vacíos → `null`.
- `ruc` único entre empresas (`409 RUC_DUPLICADO`).
- Solo el rol Administrador puede dar de alta la empresa; sin sesión → 401,
  otro rol → 403.
- `POST /api/v1/empresa` responde `201` con `UsuarioDto` actualizado
  (`empresaPendiente: false`, `empresaId` nuevo) y reemite en la misma
  respuesta el JWT de la sesión actual con el nuevo `empresaId` (cookie
  `boveda_sesion` y cabecera `X-Sesion-Expira-En`); el frontend actualiza el
  usuario con `GET /api/v1/auth/me`. No existe `POST /api/v1/auth/refresh`
  (ADR-0007).
- Inactividad de sesión (ADR-0007): `minutosInactividadSesion` por defecto 60,
  entero entre 5 y 1440. `PUT /api/v1/empresa/actual/sesion` con
  `{ minutosInactividadSesion }`: solo Administrador (otro rol 403, sin
  sesión 401); fuera de rango o no entero → `400 SESION_MINUTOS_INVALIDOS`;
  éxito `200` con el `EmpresaDto` actualizado.
- IDs: UUID v7 generados en el dominio (`Identificador.Nuevo()`), nunca
  fijos. Sin `HasData`; el único dato garantizado al arranque es el
  catálogo de roles (por nombre, con ids generados).
- Contratos (`api-rest.md`): cuerpo de `POST /api/v1/empresa`
  `{ nombre, ruc, direccion, telefono?, email? }`; `GET
  /api/v1/empresa/actual` devuelve `EmpresaDto` (`nombre`, `ruc`,
  `direccion`, `telefono`, `email`, `activo`, `minutosInactividadSesion`);
  `PUT /api/v1/empresa/actual/sesion` recibe
  `{ minutosInactividadSesion }` y devuelve `EmpresaDto`. Errores
  `ProblemDetails` con `code` estable.

## Escenarios / criterios de aceptación

- CA-01: Dado un sistema sin usuarios, cuando se registra el primer
  Administrador (correo o Google), entonces obtiene sesión con
  `empresaPendiente: true` y `empresaId: null`; todo endpoint interno
  responde 403 `EMPRESA_PENDIENTE`.
- CA-02: Dado ese Administrador sin empresa, cuando envía
  `POST /api/v1/empresa` con razón social, RUC de 11 dígitos, dirección y
  contacto opcional, entonces responde 201 con el usuario actualizado
  (`empresaPendiente: false`, `empresaId` no nulo) y la sesión reemitida con
  `empresaId` (cookie `boveda_sesion`); los endpoints internos responden 200
  sin re-login.
- CA-03: Dado un Administrador que ya registró su empresa, un segundo
  `POST /api/v1/empresa` responde 409 `EMPRESA_YA_REGISTRADA` sin crear
  otra empresa.
- CA-04: Dado un alta con RUC de longitud distinta de 11 dígitos, campos
  obligatorios vacíos o email con formato inválido, entonces responde 400
  `EMPRESA_DATOS_INVALIDOS` sin crear nada.
- CA-05: Dado un RUC ya registrado por otra empresa, el alta responde 409
  `RUC_DUPLICADO` sin crear nada.
- CA-06: Dado un usuario sin rol Administrador, el alta responde 403; sin
  sesión, 401.
- CA-07: Dada una base nueva creada por migraciones, `empresas` tiene 0
  filas y los 5 roles existen con UUID v7 generados al arrancar la API.
- CA-08: Dado el frontend con `empresaPendiente: true`, cualquier ruta del
  shell redirige a `/onboarding`; al enviar el formulario válido se entra
  al shell sin re-login.
- CA-09: Dado un Administrador con empresa, cuando guarda un valor de
  `minutosInactividadSesion` entre 5 y 1440, `GET /api/v1/empresa/actual` lo
  devuelve y las sesiones respetan ese límite de inactividad; un valor fuera
  de rango o no entero responde `400 SESION_MINUTOS_INVALIDOS`; un
  usuario no Administrador recibe `403`.

## Diseño de la solución

- **Dominio:** `Empresa` con `Id` v7, `Nombre`, `Ruc`, `Direccion`,
  `Telefono`, `Email`, `MinutosInactividadSesion` (default 60; ADR-0007),
  `Activo`, `CreadoEn`, `ActualizadoEn`; `Identificador.Nuevo()` centraliza
  `Guid.CreateVersion7()`.
- **Persistencia:** `EmpresaConfiguration` (tabla `empresas`, longitudes,
  índice único de `Ruc`, `MinutosInactividadSesion` con default 60, sin
  `HasData`); migración `Inicial` (ampliada por `SesionDeslizante` con la
  columna de inactividad); `UsuarioApp.EmpresaId` nullable con navegación
  `Empresa?`.
- **Aplicación/Infraestructura:** `CrearEmpresaRequest`,
  `ConfigurarSesionRequest`, `IOnboardingService`/`OnboardingService`
  (valida, comprueba RUC único, crea y asigna); `AlmacenService.ConfigurarSesionAsync`
  valida rango 5–1440 y actualiza la empresa; `AuthService` crea el bootstrap
  sin empresa; `JwtTokenService` emite el claim `empresaId` solo si existe;
  `AdminUsuariosService` hace heredar la empresa del Administrador a las
  cuentas que crea; `SesionService` resuelve los minutos de inactividad de la
  empresa.
- **API:** `EmpresaController` expone `POST /api/v1/empresa`,
  `GET /api/v1/empresa/actual` y `PUT /api/v1/empresa/actual/sesion`
  (Administrador); tras el alta reemite la sesión con `empresaId`; los
  endpoints internos traducen la ausencia del claim `empresaId` en `403
  EMPRESA_PENDIENTE`.
- **Frontend:** `AuthProvider` (`empresaPendiente`, `crearEmpresa` con
  `GET /auth/me` tras el alta, sesión sin tokens), `RequireEmpresa`, ruta
  `/onboarding`, `OnboardingEmpresaPage` y `ConfiguracionSesionPage` en
  `/admin/configuracion`; el formulario de empresa no precarga datos.
- **Referencias:** ADR-0006, ADR-0007, ADR-0003, ADR-0002, spec-001,
  spec-002, `modelo-de-datos.md`, `api-rest.md`, `diseno-interfaz.md`,
  `estructura-frontend.md`.

## Enmienda 2026-12-22 — Selección de unidades de medida en el onboarding

- **Motivo:** las unidades de medida dejan de ser texto libre y pasan a ser
  un catálogo maestro global con configuración por empresa (ADR-0009). El
  responsable pide que el onboarding pregunte explícitamente qué unidades
  usará la empresa, sin asumir ninguna por defecto.
- **Reglas/contratos:**
  - El arranque de la API garantiza **roles + catálogo maestro de unidades
    de medida** por código, con UUID v7 generados y sin `HasData`
    (amplía CA-07 y ADR-0006). Una base nueva migrada tiene 0 empresas, 0
    configuraciones de unidad y el maestro de unidades se crea al arrancar.
  - `POST /api/v1/empresa` añade `unidadesMedida`: lista no vacía de
    `{ unidadMedidaId, decimales, cantidadMinima, incremento }`; cada
    unidad debe existir en el catálogo maestro y no repetirse; se validan
    las reglas de ADR-0009 (decimales 0–3, enteras sin decimales, mínimo e
    incremento > 0 y coherentes). Lista vacía o datos inválidos → 400
    `EMPRESA_DATOS_INVALIDOS`; unidad inexistente → 400.
  - El alta crea la empresa y sus `empresa_unidades_medida` en la misma
    transacción. `GET /api/v1/unidades-medida/maestras` (Administrador sin
    empresa) alimenta la pantalla de onboarding; el formulario inicia con
    la guía de uso y los valores recomendados editables y exige marcar al
    menos una unidad.
  - `GET /api/v1/empresa/actual` no cambia su contrato base; las unidades
    configuradas se consultan por `/api/v1/unidades-medida`.
- **Criterios añadidos:**
  - CA-10: Dado un Administrador sin empresa en `/onboarding`, cuando
    completa el formulario sin seleccionar ninguna unidad, entonces no
    puede continuar (validación en UI y 400 en API); al seleccionar una o
    varias con su configuración y registrar la empresa, éstas quedan
    guardadas como configuración inicial de la empresa.
  - CA-11: Dada una base recién migrada, al arrancar la API las unidades
    maestras existen con UUID v7 generados y sin `HasData` en migraciones;
    los 5 roles también existen.
- **Plan añadido:**
  - [ ] 8. **Enmienda 2026-12-22:** `UnidadMedida` maestro +
    `EmpresaUnidadMedida`, `UnidadMedidaSeederHostedService`, ampliación de
    `POST /api/v1/empresa` y pantalla de onboarding con selección y
    configuración de unidades; pruebas de integración de CA-10/CA-11.

## Plan de ejecución

- [x] 1. Modelo y configuración EF de `empresas` sin semilla, con RUC único
      y UUID v7 generado; migración `Inicial` regenerada y esquema de
      desarrollo reseteado; verificado 5 roles y 0 empresas tras arrancar.
- [x] 2. Backend: `OnboardingService`, `POST /api/v1/empresa`, DTOs con
      `empresaPendiente`, claim condicional y `403 EMPRESA_PENDIENTE`.
- [x] 3. Frontend: `RequireEmpresa`, `/onboarding`, `OnboardingEmpresaPage`
      y actualización de sesión sin re-login. `npm run build` en verde.
- [x] 4. Pruebas: integración HTTP bootstrap → 403 → onboarding → sesión con
      empresa → 200 → 409 repetido → 403 por rol; suite completa.
- [x] 5. Documentación: ADR-0006, enmiendas de spec-001/spec-002 y docs
      canónicos actualizados.
- [x] 6. **Enmienda 2026-12-20 (ADR-0007, sesión deslizante):**
      `MinutosInactividadSesion` en `Empresa` (default 60, rango 5–1440),
      `PUT /api/v1/empresa/actual/sesion`, `GET /empresa/actual` ampliado,
      reemisión del JWT con `empresaId` en `POST /api/v1/empresa` (sin
      `/auth/refresh`), `ConfiguracionSesionPage` en `/admin/configuracion`,
      migración `SesionDeslizante` aplicada en Neon, tests de integración de
      configuración (rango, rol y efecto en sesiones nuevas): 23/23 en verde;
      ADR-0007 y docs canónicos actualizados.
- [ ] 7. **Revisión del responsable:** confirmar la spec para cambiar su
      estado a Aprobada; verificación en navegador de CA-02 y CA-08/CA-09 y
      commit en `main` pendientes de su revisión/autorización.
