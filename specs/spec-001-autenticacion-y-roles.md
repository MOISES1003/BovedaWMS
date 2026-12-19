# Spec 001: Autenticación y roles

- Estado: Aprobada
- Fecha: 2026-12-17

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
  - JWT de acceso (≈1 h, claims: usuario, rol, empresa) + refresh token
    rotatorio en cookie `HttpOnly`/`Secure`, revocable al cerrar sesión.
  - Cuentas internas creadas por el Administrador: alta, deshabilitar,
    asignación de rol/empresa y restablecer contraseña.
  - **Bootstrap del primer usuario:** si no existe ningún usuario, el
    primer registro (formulario correo/contraseña o Google) crea la cuenta
    como **Administrador** de la Empresa Principal y devuelve sesión.
    Después de ese momento el registro se cierra.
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
  devuelve ningún dato.
- Una cuenta deshabilitada no inicia sesión por ninguna vía.
- Bootstrap: si `usuarios` está vacío, el primer registro por correo o
  Google crea un Administrador en la Empresa Principal; cualquier
  intento posterior de registro responde 409 y Google sin cuenta se
  rechaza como hasta ahora.
- Contratos API (api-rest.md): `POST /auth/login`, `POST /auth/google`,
  `POST /auth/refresh`, `POST /auth/logout`, `GET /auth/me`; errores
  `ProblemDetails` con `code` estable.

## Escenarios / criterios de aceptación

- CA-01: Dado un usuario activo, cuando inicia sesión con
  correo/contraseña, entonces obtiene JWT válido y cookie de refresh.
- CA-02: Dado un usuario activo con cuenta vinculada a Google, cuando
  inicia sesión con Google, entonces entra con su misma cuenta y rol (sin
  duplicar) y recibe la misma sesión JWT.
- CA-03: Dado un JWT caducado y refresh válido, cuando la API recibe la
  petición, entonces responde 401 y el refresh permite emitir uno nuevo
  sin reingresar credenciales.
- CA-04: Dado un refresh válido, cuando se renueva, entonces el anterior
  queda revocado (rotación) y reutilizarlo lo invalida a él y a su cadena.
- CA-05: Al cerrar sesión, el refresh token queda revocado y no sirve.
- CA-06: Contraseña incorrecta, correo de Google sin cuenta, o cuenta
  deshabilitada → acceso denegado, sin crear sesión.
- CA-07: Un endpoint solo-Administrador responde 403 a un Operario
  autenticado.
- CA-08: El Administrador puede crear usuarios (rol + empresa),
  deshabilitarlos y restablecer su contraseña.
- CA-09: Ningún secreto (clave JWT, credenciales Google, connection string
  de Neon) está en el repositorio; todo llega por variables de entorno.
- CA-10: Dado el sistema sin usuarios, cuando la primera persona se
  registra por correo (o entra con Google), entonces su cuenta queda como
  Administrador con sesión iniciada. Dado que ya existe un usuario, un
  segundo intento de registro responde 409 y Google sin cuenta es
  rechazado.

## Diseño de la solución

Referencias: ADR-0002, ADR-0003, `docs/architecture/modulos.md` (módulo
Identidad), `modelo-de-datos.md` (tablas `usuarios`, `roles`,
`usuario_logins`, `sesiones_refresco`), `api-rest.md` y
`estructura-frontend.md` (sección «Autenticación en el frontend»).

- **Flujo tradicional:** `POST /auth/login` valida contra Identity →
  JWT (memoria en el frontend) + refresh `HttpOnly`.
- **Flujo Google:** botón GIS en `/login` → ID token → `POST /auth/google`
  verifica firma/audiencia contra el client id configurado, exige correo
  verificado, busca la cuenta por email normalizado y la vincula en
  `usuario_logins` si aún no lo está → misma emisión de sesión.
- **Refresh:** el cliente HTTP, ante un 401, intenta `POST /auth/refresh`
  una vez y reintenta; si falla, limpia la sesión y vuelve a `/login`.
  El backend guarda solo el hash del refresh y rota en cada renovación.
- **Frontend:** rutas protegidas por rol (`RequireRole`); el access token
  nunca se persiste en `localStorage`. Pantalla de login según
  `diseno-interfaz.md`.
- **Configuración:** `Jwt__SigningKey`, `Authentication__Google__ClientId`
  (y secreto si el flujo lo requiere) solo por variables de entorno.

## Plan de ejecución

- [x] 0. **Puerta:** aprobada por el responsable (2026-12-17), junto con
      ADR-0004 y ADR-0005.
- [x] 1. Modelo: tablas de Identity + `empresas` + `sesiones_refresco`.
      Migración `InicialSpec001` **aplicada en Neon** (2026-12-17) usando
      los user-secrets locales del responsable (sin leerlos en el repo).
      Verificado: `GET /health` 200, login falso 401 (consulta a
      `usuarios` OK) y registro débil 400 sin crear usuario.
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
      BD (CA-01…CA-08 de punta a punta).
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
- [ ] 7. Cierre: `docs/development/` actualizado; commits en `main`
      pendientes de que el responsable revise y autorice el primer commit.
- Riesgos: orígenes autorizados de Google mal configurados (bloquea CA-02
  en local); reutilización del refresh en pestañas múltiples. En la misma
  pestaña lo mitiga el refresh single-flight del cliente (corrección
  2026-12-18, ver paso 6); entre pestañas queda pendiente una ventana de
  gracia en el backend si se observa.
