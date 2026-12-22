# ADR-0007: Sesión deslizante en cookie HttpOnly sin refresh token

- Estado: Aceptado
- Fecha: 2026-12-20

## Contexto

El modelo inicial (ADR-0002) combinaba un access token JWT de 1 h en memoria
del frontend con un refresh token rotatorio en cookie `HttpOnly` y un
endpoint `POST /api/v1/auth/refresh`. En pruebas reales de navegador se
observó un cierre masivo de sesiones: peticiones concurrentes o el doble
montaje de `StrictMode` enviaban el mismo refresh, el backend lo interpretaba
como reúso y revocaba la cadena completa; en varias pestañas el riesgo es
permanente porque la cookie se comparte pero la memoria no.

El responsable del proyecto descartó seguir parcheando la rotación de refresh
y definió un modelo más simple: la sesión vive solo en una cookie `HttpOnly`
gestionada por el backend, cada respuesta autenticada entrega un token nuevo
con 1 h de vida, y la inactividad es configurable por el Administrador.

## Opciones consideradas

1. **Mantener refresh rotatorio** con más ventana de gracia, single-flight por
   pestaña y coordinación entre pestañas: sigue habiendo dos tokens, una
   tabla de refresh y carreras por resolver.
2. **Sesión deslizante sin refresh** (elegida): un único JWT en cookie
   `HttpOnly`, renovado en cada petición autenticada contra una sesión en
   servidor que registra actividad e inactividad configurable.
3. **Token opaco de sesión** sin JWT: obligaría a consultar la BD en cada
   petición para resolver claims y rompería el formato JWT acordado en
   ADR-0002.

## Decisión

1. **JWT en cookie `HttpOnly`.** El access token (1 h, claim `sub`, roles,
   `empresaId` condicional, `sid` y `jti`) viaja en la cookie
   `boveda_sesion` (`HttpOnly`, `SameSite=Lax`, `Secure` en HTTPS,
   `Path=/`). El frontend nunca lee ni guarda el token: desaparecen
   `tokenStore.ts`, `POST /api/v1/auth/refresh`, `IRefreshTokenService` y la
   tabla `sesiones_refresco`.
2. **Sesión en servidor con historial de tokens.** Tabla `sesiones_usuario`
   (una fila por dispositivo/navegador: `id`, `usuario_id`, `creado_en`,
   `ultima_actividad_en`, `expira_en`, `revocado_en`, `revocado_motivo`) y
   tabla `sesiones_token` (`id`, `sesion_id`, hash SHA-256 del `jti`,
   `emitido_en`, `expira_en`, índice único por hash). Nunca se guarda el JWT
   completo, solo el hash del `jti`.
3. **Renovación deslizante en cada respuesta autenticada.** Un middleware de
   sesión (`SesionDeslizanteMiddleware`) valida la sesión activa, el tiempo
   de inactividad y que el `jti` corresponda a un token emitido dentro de la
   ventana de inactividad; rota el `jti`, actualiza `ultima_actividad_en` y
   `expira_en`, emite un JWT nuevo en `Set-Cookie` y expone la nueva fecha de
   caducidad en la cabecera `X-Sesion-Expira-En` (permitida por CORS con
   `WithExposedHeaders`). Se purgan los tokens ya fuera de la ventana al
   rotar. Aceptar cualquier token emitido dentro de la ventana tolera
   peticiones concurrentes y respuestas fuera de orden sin revocar la sesión.
   Se omite la rotación en `login`, `google`, `register` y `logout` (y en
   `logout-all`, que valida y luego revoca todas las sesiones).
4. **Inactividad configurable por el Administrador.** `empresas.minutos_inactividad_sesion`
   (por defecto 60, rango 5–1440) se edita con
   `PUT /api/v1/empresa/actual/sesion` (solo rol Administrador) y se expone
   en `EmpresaDto`/`GET /api/v1/empresa/actual`. La sesión caduca por
   inactividad al llegar a ese límite (o antes si el JWT configurado en
   `Jwt:AccessTokenMinutes` es más corto). Una sesión que supera el límite se
   revoca con motivo `INACTIVIDAD` y la petición recibe `401` con código
   `SESION_EXPIRADA`; un token desconocido o de una sesión revocada responde
   `401 SESION_INVALIDA`. Ante estos 401 (y `CUENTA_DESHABILITADA`) el
   backend borra la cookie.
5. **Onboarding sin re-login.** `POST /api/v1/empresa` reemite en la misma
   respuesta el JWT de la sesión actual con el nuevo claim `empresaId`
   (sustituyendo la cookie y la cabecera de expiración); el frontend refresca
   el usuario con `GET /api/v1/auth/me`.
6. **Salida.** `POST /api/v1/auth/logout` revoca la sesión actual y borra la
   cookie; `POST /api/v1/auth/logout-all` revoca todas las sesiones de
   BovedaWMS del usuario y borra la cookie, sin tocar la sesión de Google ni
   las cuentas de otros usuarios. Deshabilitar una cuenta o restablecer su
   contraseña revoca todas sus sesiones.
7. **Respuestas de sesión.** `login`, `google`, `register` y `GET /auth/me`
   devuelven `{ expiraEn, usuario }` (sin token en el cuerpo).
8. **Protección CSRF por origen.** Al viajar la autenticación en cookie, las
   peticiones `POST`, `PUT`, `PATCH` y `DELETE` con cabecera `Origin` solo se
   aceptan si el origen está en `Cors:Origenes` (por defecto
   `http://localhost:5173` y `http://127.0.0.1:5173`) o coincide con el
   propio host; si no, `403 CSRF_ORIGEN_INVALIDO`. Las herramientas sin
   navegador que no envían `Origin` (tests de integración, curl) no se
   bloquean.
9. **Frontend sin tokens.** `apiFetch` usa `credentials: 'include'`, propaga
   la cabecera de expiración y ante un `401` en endpoint protegido limpia
   usuario y caché de React Query y redirige a `/login`. `AuthProvider`
   restaura la sesión con `GET /auth/me` y programa el aviso/cierre por fecha
   absoluta de expiración, reevaluándola al volver a la pestaña
   (`visibilitychange`, `focus`, `pageshow`) por si el navegador congela
   temporizadores. El shell ofrece «Cerrar sesión en todos los dispositivos».

## Consecuencias

- Positivo: desaparece la carrera de refresh y el cierre masivo de sesiones;
  el frontend no maneja ningún token; la inactividad se controla por empresa
  desde la interfaz; el logout global es explícito y no afecta a Google.
- Coste: cada petición autenticada escribe en la BD (rotación del `jti` y
  actualización de la sesión) y la cookie es el único mecanismo de
  autenticación de la API, por lo que clientes sin navegador deben gestionar
  la cookie manualmente. La protección CSRF pasa a ser responsabilidad del
  backend mediante `Origin`.
- Migración: `SesionDeslizante` elimina `sesiones_refresco`, crea
  `sesiones_usuario` y `sesiones_token` y añade
  `empresas.minutos_inactividad_sesion`. No se destruye la base de desarrollo
  (estaba vacía de usuarios).
- Matiza ADR-0002 en lo relativo al refresh token (sustituido por esta sesión
  deslizante) y ADR-0005 en el papel del cliente HTTP (ya no refresca tokens).
  Las specs 001 y 009 se enmiendan en la misma fecha.
