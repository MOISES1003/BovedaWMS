# Spec 001: Autenticación y roles

- Estado: Aprobada
- Fecha: 2026-12-17 (enmienda 2026-12-20: ADR-0006, onboarding de empresa e
  ids UUID v7 autogenerados; enmienda 2026-12-20: ADR-0007, sesión deslizante
  en cookie `HttpOnly` sin refresh token e inactividad configurable)

## Contexto y problema

El personal interno necesita acceder a BovedaWMS (Fase 1) y hoy no existe
ningún mecanismo de acceso: sin identidad no se puede aplicar la
trazabilidad con responsable (R-01/R-02) ni el aislamiento por empresa
(R-12). El proyecto ha definido doble vía de acceso —Google y
correo/contraseña— con sesión JWT emitida por el backend (ADR-0002).

## Objetivo comprobable

Un usuario interno activo puede entrar por cualquiera de las dos vías y
obtener una sesión JWT utilizable por el frontend; el 100 % de los accesos
sin sesión válida o sin permiso reciben 401/403, y cada acción queda
atribuida a un usuario y una empresa.

## Alcance y «no tocar»

- Incluye:
  - Login tradicional (correo + contraseña).
  - Login con Google: el frontend obtiene el ID token con Google Identity
    Services y el backend lo verifica y vincula a la cuenta existente con
    el mismo correo verificado.
  - JWT de acceso (≈1 h, claims: usuario, rol, `empresaId` si la cuenta ya
    tiene empresa —ausente mientras está pendiente de onboarding—, `sid` y
    `jti`) en cookie `HttpOnly`/`Secure`/`SameSite=Lax` **`boveda_sesion`**,
    con **sesión deslizante**: cada respuesta autenticada rota el token y
    mantiene viva la sesión mientras haya actividad dentro de los minutos de
    inactividad configurados por el Administrador (por defecto 60). Sin
    refresh token ni endpoint de refresh (ADR-0007). Revocable al cerrar
    sesión; `logout` cierra la sesión actual y `logout-all` todas las de
    BovedaWMS del usuario (sin tocar Google).
  - Cuentas internas creadas por el Administrador: alta, deshabilitar,
    asignación de rol/empresa y restablecer contraseña.
  - **Bootstrap del primer usuario:** si no existe ningún usuario, el
    primer registro (formulario correo/contraseña o Google) crea la cuenta
    como **Administrador sin empresa** y devuelve sesión con
    `empresaPendiente: true`. Antes de entrar al dashboard debe registrar su
    empresa en el onboarding (`POST /api/v1/empresa`, spec-009). Después de
    ese momento el registro se cierra.
  - Protección de endpoints: sin token válido → 401; sin permiso → 403.
- No incluye:
  - Registro público ordinario (se decidirá para clientes/transportistas
    en Fase 2), **excepto el bootstrap** del primer usuario. Después del
    bootstrap, un Google sin cuenta previa no crea usuario.
  - Recuperación de contraseña por correo (no hay notificaciones en MVP).
  - MFA, verificación de correo, otros proveedores sociales.
  - Portales de Cliente/Transportista (Fase 2).
- No tocar:
  - Stack (ADR-0001), modelo multi-empresa (ADR-0003) ni reglas R-01/R-12.
  - Tablas de negocio distintas de usuarios/sesiones de esta spec.

## Reglas y contratos

- R-02: ninguna operación se registra sin usuario autenticado.
- R-12: el token identifica la empresa; sin empresa resuelta no se
  devuelve ningún dato: los endpoints internos responden `403` con
  `code: EMPRESA_PENDIENTE`.
- Una cuenta deshabilitada no inicia sesión por ninguna vía.
- Bootstrap: si `usuarios` está vacío, el primer registro por correo o
  Google crea un Administrador sin empresa; cualquier intento posterior de
  registro responde 409 y Google sin cuenta se rechaza como hasta ahora.
- Los roles son el único dato que el sistema garantiza al arranque: se
  crean por nombre si faltan, con UUID v7 generados (ADR-0006). No hay
  semillas de usuarios ni de empresa.
- Los usuarios que crea el Administrador heredan su empresa; el alta no
  recibe `empresaId`.
- Contratos API (api-rest.md): `POST /auth/register`, `POST /auth/login`,
  `POST /auth/google`, `POST /auth/logout`, `POST /auth/logout-all` y
  `GET /auth/me` (sin `POST /auth/refresh`); errores `ProblemDetails` con
  `code` estable. `login`, `google`, `register` y `me` devuelven
  `{ expiraEn, usuario }` sin token en el cuerpo; la cookie viaja en
  `Set-Cookie` y cada respuesta autenticada expone la nueva caducidad en
  `X-Sesion-Expira-En`. Las escrituras con cabecera `Origin` se validan
  contra `Cors:Origenes` (`403 CSRF_ORIGEN_INVALIDO`).
- Errores de sesión: `401 SESION_INVALIDA` (sesión inexistente/revocada o
  `jti` desconocido/fuera de ventana) y `401 SESION_EXPIRADA` (inactividad
  superada, con revocación motivo `INACTIVIDAD`); en ambos se borra la
  cookie.
- Inactividad configurable (ADR-0007): `empresas.minutos_inactividad_sesion`
  (default 60, rango 5–1440), editable solo por Administrador vía
  `PUT /api/v1/empresa/actual/sesion` (`400 SESION_MINUTOS_INVALIDOS` fuera
  de rango). La sesión caduca al llegar a ese límite o antes si
  `Jwt:AccessTokenMinutes` es menor.

## Escenarios / criterios de aceptación

- CA-01: Dado un usuario activo, cuando inicia sesión con
  correo/contraseña, entonces obtiene una cookie `HttpOnly` `boveda_sesion`
  con JWT válido y la respuesta `{ expiraEn, usuario }` sin token en el
  cuerpo.
- CA-02: Dado un usuario activo con cuenta vinculada a Google, cuando
  inicia sesión con Google, entonces entra con su misma cuenta y rol (sin
  duplicar) y recibe la misma sesión.
- CA-03: Dado un usuario que supera los minutos de inactividad configurados,
  cuando la API recibe su siguiente petición, entonces responde `401
  SESION_EXPIRADA`, revoca la sesión (motivo `INACTIVIDAD`) y borra la
  cookie; no hay refresh que la reanime.
- CA-04: Dado un usuario con sesión activa, cuando realiza peticiones
  autenticadas, entonces cada respuesta emite una cookie nueva (otro `jti`),
  actualiza `ultima_actividad_en` y `expira_en`, expone
  `X-Sesion-Expira-En` y purga los tokens fuera de la ventana; un token
  recién emitido dentro de la ventana sigue siendo aceptado (peticiones
  concurrentes o respuestas fuera de orden) sin revocar la sesión.
- CA-05: Al cerrar sesión, la sesión actual queda revocada y su cookie
  borrada; `logout-all` revoca todas las sesiones de BovedaWMS del usuario
  sin afectar la sesión de Google ni a otros usuarios.
- CA-06: Contraseña incorrecta, correo de Google sin cuenta, o cuenta
  deshabilitada → acceso denegado, sin crear sesión. Una sesión de una
  cuenta deshabilitada deja de renovarse (401) y la cuenta deshabilitada o
  con contraseña restablecida pierde todas sus sesiones.
- CA-07: Un endpoint solo-Administrador responde 403 a un Operario
  autenticado.
- CA-08: El Administrador puede crear usuarios (rol + empresa),
  deshabilitarlos y restablecer su contraseña.
- CA-09: Ningún secreto (clave JWT, credenciales Google, connection string
  de Neon) está en el repositorio; todo llega por variables de entorno.
- CA-10: Dado el sistema sin usuarios, cuando la primera persona se
  registra por correo (o entra con Google), entonces su cuenta queda como
  Administrador con sesión iniciada y `empresaPendiente: true` (sin
  empresa). Dado que ya existe un usuario, un segundo intento de registro
  responde 409 y Google sin cuenta es rechazado.
- CA-11: Dado un Administrador con `empresaPendiente: true`, cuando
  consulta cualquier endpoint interno, entonces recibe `403` con
  `EMPRESA_PENDIENTE`; cuando registra su empresa válida, la cuenta queda
  asociada y, con la sesión reemitida con `empresaId` (sin re-login), los
  endpoints internos responden 200. Un segundo alta de empresa para la misma
  cuenta responde `409` (`EMPRESA_YA_REGISTRADA`).
- CA-12: Dado un RUC que no tiene 11 dígitos o que ya pertenece a otra
  empresa, el alta de empresa responde `400` (`EMPRESA_DATOS_INVALIDOS`) o
  `409` (`RUC_DUPLICADO`) y no crea nada.
- CA-13: Dado un Administrador con empresa, cuando configura
  `PUT /api/v1/empresa/actual/sesion` con un valor entre 5 y 1440, entonces
  la configuración se guarda y una sesión nueva caduca por inactividad en
  esos minutos; un valor fuera de rango responde `400
  SESION_MINUTOS_INVALIDOS`; otro rol recibe `403`.
- CA-14: Dado un origen no permitido, cuando llega una petición `POST`,
  `PUT`, `PATCH` o `DELETE` con cabecera `Origin`, entonces responde `403
  CSRF_ORIGEN_INVALIDO` sin modificar la sesión.

## Diseño de la solución

Referencias: ADR-0002, ADR-0003, **ADR-0007** (sesión deslizante),
`docs/architecture/modulos.md` (módulo Identidad),
`modelo-de-datos.md` (tablas `usuarios`, `roles`, `usuario_logins`,
`sesiones_usuario`, `sesiones_token`), `api-rest.md` y
`estructura-frontend.md` (sección «Autenticación en el frontend»).

- **Flujo tradicional:** `POST /auth/login` valida contra Identity → crea
  sesión en `sesiones_usuario`, registra el hash del `jti` y entrega el JWT
  en la cookie `HttpOnly` `boveda_sesion` → `{ expiraEn, usuario }`.
- **Flujo Google:** botón GIS en `/login` → ID token → `POST /auth/google`
  verifica firma/audiencia contra el client id configurado, exige correo
  verificado, busca la cuenta por email normalizado y la vincula en
  `usuario_logins` si aún no lo está → misma emisión de sesión.
- **Sesión deslizante (ADR-0007):** `SesionDeslizanteMiddleware` valida en
  cada petición autenticada la sesión activa, la inactividad (contra
  `empresas.minutos_inactividad_sesion`), el `jti` emitido dentro de la
  ventana y rota el token (nuevo `Set-Cookie` + `X-Sesion-Expira-En`). Omite
  `login`/`google`/`register`/`logout`; `logout-all` valida y luego revoca
  todas. Al superar la inactividad o si el token no es válido, el middleware
  lanza `AuthException` y el manejo de errores responde 401 y borra la
  cookie. No existe `POST /auth/refresh` ni tabla `sesiones_refresco`.
- **CSRF:** middleware de `Origin` en `POST`/`PUT`/`PATCH`/`DELETE` contra
  `Cors:Origenes` y el propio host (`403 CSRF_ORIGEN_INVALIDO`); CORS con
  `WithExposedHeaders("X-Sesion-Expira-En")` y `AllowCredentials`.
- **Frontend:** `apiFetch` con `credentials: 'include'` y sin tokens;
  `AuthProvider` restaura la sesión con `GET /auth/me`, programa el cierre
  por la fecha absoluta de `expiraEn` (más revisión en
  `visibilitychange`/`focus`/`pageshow`), limpia usuario y caché ante 401 y
  ofrece «Cerrar sesión en todos los dispositivos». Rutas protegidas por rol
  (`RequireRole`) y por empresa registrada (`RequireEmpresa` →
  `/onboarding` mientras `empresaPendiente`). Pantalla de login y onboarding
  según `diseno-interfaz.md`.
- **Onboarding (ADR-0006):** `POST /api/v1/empresa` crea la empresa del
  Administrador autenticado y reemite en la misma respuesta el JWT de la
  sesión con `empresaId` (sin re-login); el frontend actualiza el usuario con
  `GET /auth/me`.
- **Configuración:** `Jwt__SigningKey`, `Authentication__Google__ClientId`
  (y secreto si el flujo lo requiere), `Cors__Origenes__N` solo por variables
  de entorno.

## Plan de ejecución

- [x] 0. **Puerta:** aprobada por el responsable (2026-12-17), junto con
      ADR-0004 y ADR-0005.
- [x] 1. Modelo: tablas de Identity + `empresas` + `sesiones_refresco`.
      Migración `InicialSpec001` **aplicada en Neon** (2026-12-17) usando
      los user-secrets locales del responsable (sin leerlos en el repo).
      Verificado: `GET /health` 200, login falso 401 (consulta a
      `usuarios` OK) y registro débil 400 sin crear usuario. (Sustituida por
      la migración única `Inicial`, ver enmienda del paso 8; esta a su vez
      ampliada por `SesionDeslizante`, paso 9.)
- [x] 2. Backend: login tradicional, JWT, refresh rotatorio, logout,
      `GET /auth/me`, guardas 401/403 por rol. Verificación por tests
      unitarios; integración contra BD pendiente de Neon.
- [x] 3. Backend: login Google (verificar ID token, vincular por correo,
      denegar sin cuenta).
- [x] 4. Backend: administración de usuarios (alta, deshabilitar, rol,
      empresa, reset por admin).
- [x] 5. Frontend: pantalla de login (correo + Google GIS), `AuthProvider`
      en memoria, reintento tras refresh, rutas protegidas por rol y
      pantalla de administración. Verificación en navegador pendiente de
      BD (CA-01…CA-08 de punta a punta). (El «AuthProvider en memoria» y
      el reintento tras refresh se sustituyen por la sesión deslizante del
      paso 9.)
- [ ] 6. Pruebas: ✅ unitarias de emisión/rotación (5/5 en verde) y humo
      contra Neon (health/login-401/register-400); ❌ falta la verificación
      en navegador de CA-01…CA-10 tras crear el primer usuario (tarea del
      responsable) y CA-02 requiere configurar Google.
      - **Corrección 2026-12-18 (401 en todas las consultas):** el doble
        montaje de StrictMode y los 401 concurrentes disparaban refreshes en
        paralelo con la misma cookie; el segundo aparentaba reúso y el
        backend revocaba la cadena, y la UI nunca limpiaba la sesión muerta.
        Corregido en el cliente: refresh single-flight (también en el
        bootstrap), renovación proactiva si al token le quedan ≤ 2 min,
        limpieza de sesión y vuelta a `/login` si el refresh falla, y React
        Query sin reintentos en 401/403. Detalle en
        `docs/development/sesion-y-renovacion-token.md`. Verificación en
        navegador pendiente del responsable.
      - **Corrección 2026-12-18 (botón de Google):** `window.google` puede
        existir antes que `window.google.id` y el login explotaba al llamar
        `initialize`. El loader GIS ahora espera a que `id` esté disponible
        (promesa única, timeout 5 s), inicializa una sola vez y degrada al
        botón de fallback si GIS no carga; un fallo de Google ya no tumba
        la pantalla.
      - **Corrección 2026-12-20 (namespace de GIS):** el loader comprobaba e
        invocaba `window.google.id`, pero Google Identity Services expone su
        API en `window.google.accounts.id`; por eso esperaba el timeout,
        mostraba el botón de fallback y el aviso de «red o bloqueador».
        Corregido el tipo, la espera del script (8 s) y las llamadas
        `initialize`/`renderButton` sobre `window.google.accounts.id`.
- [x] 8. **Enmienda 2026-12-20 (ADR-0006):** bootstrap sin empresa,
      `empresaPendiente`, `403 EMPRESA_PENDIENTE`, onboarding
      `POST /api/v1/empresa`, roles creados al arranque con UUID v7,
      migración `Inicial` regenerada y BD de desarrollo reseteada. Tests:
      integración HTTP de bootstrap → 403 → onboarding → sesión con empresa
      → 200 → rol insuficiente 403.
- [x] 9. **Enmienda 2026-12-20 (ADR-0007, sesión deslizante sin refresh):**
      - Backend: `SesionUsuario`/`SesionToken`, `ISesionService`/
        `SesionService`, `JwtTokenService` con `sid`/`jti`,
        `SesionDeslizanteMiddleware`, cookie `boveda_sesion` y cabecera
        `X-Sesion-Expira-En`, middleware CSRF por `Origin`, CORS con
        cabecera expuesta; eliminados `IRefreshTokenService`,
        `RefreshTokenService`, `SesionRefresco` y `POST /auth/refresh`;
        `logout-all`; reemisión de sesión tras onboarding;
        `Empresa.MinutosInactividadSesion` y
        `PUT /api/v1/empresa/actual/sesion`.
      - Migración `SesionDeslizante` aplicada en Neon (elimina
        `sesiones_refresco`, crea `sesiones_usuario` y `sesiones_token`,
        añade `minutos_inactividad_sesion`); roles y datos existentes
        intactos.
      - Frontend: `apiFetch` con `credentials: 'include'` y sin tokens,
        `AuthProvider` con expiración absoluta + eventos de visibilidad,
        limpieza de caché ante 401, botón «Cerrar sesión en todos los
        dispositivos», `ConfiguracionSesionPage`; eliminado `tokenStore.ts`.
      - Tests: `JwtTokenServiceTests`, `SesionServiceTests` e integración
        HTTP (rotación de cookie por respuesta, inactividad → 401
        `SESION_EXPIRADA`, configuración por Administrador, logout y
        logout-all, CSRF): 23/23 en verde; `dotnet build` y `npm run build`
        limpios.
      - Documentación: ADR-0007, enmiendas de spec-001/spec-009 y docs
        canónicos actualizados. Verificación en navegador pendiente del
        responsable.
- [ ] 7. Cierre: `docs/development/` actualizado; commits en `main`
      pendientes de que el responsable revise y autorice el primer commit.
- Riesgos: orígenes autorizados de Google mal configurados (bloquea CA-02
  en local). La carrera de refresh concurrente queda eliminada con ADR-0007.
  Cada petición autenticada escribe en BD (rotación de `jti`): vigilar el
  coste si el tráfico crece; clientes sin navegador deben enviar la cookie
  manualmente.
