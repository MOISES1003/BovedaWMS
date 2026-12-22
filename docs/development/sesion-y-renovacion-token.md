# Sesión y renovación del token — BovedaWMS

Nota operativa de la autenticación (spec-001, spec-009). El contrato vive en
las specs, en `docs/architecture/estructura-frontend.md` («Autenticación en
el frontend») y en **ADR-0007** (sesión deslizante en cookie `HttpOnly` sin
refresh token); aquí queda el flujo y cómo diagnosticar un 401.

## Cómo funciona hoy

- **Token único:** JWT de 60 minutos (`Jwt:AccessTokenMinutes`) en la cookie
  `HttpOnly` `boveda_sesion` (`SameSite=Lax`, `Secure` en HTTPS, `Path=/`).
  El frontend no lee ni guarda ningún token; no hay `tokenStore.ts` ni
  `POST /api/v1/auth/refresh`.
- **Sesión en servidor:** al hacer login/registro/Google se crea una fila en
  `sesiones_usuario` y se registra el hash SHA-256 del `jti` en
  `sesiones_token`. La sesión guarda `ultima_actividad_en` y `expira_en`.
- **Renovación deslizante:** en **cada respuesta autenticada** el backend
  valida la sesión, comprueba la inactividad, rota el `jti` (emite un JWT
  nuevo en `Set-Cookie`), actualiza la actividad y expone la nueva caducidad
  en la cabecera `X-Sesion-Expira-En`. Los tokens emitidos dentro de la
  ventana de inactividad se aceptan (peticiones concurrentes o respuestas en
  otro orden) y los más antiguos se purgan al rotar.
- **Inactividad configurable:** `empresas.minutos_inactividad_sesion`
  (por defecto 60; rango 5–1440), editable por el Administrador con
  `PUT /api/v1/empresa/actual/sesion` y visible en `GET /empresa/actual`.
  La sesión caduca antes si el JWT configurado dura menos. Si se supera la
  inactividad, la sesión se revoca con motivo `INACTIVIDAD` y la siguiente
  petición recibe `401 SESION_EXPIRADA`; un token desconocido o de una sesión
  revocada recibe `401 SESION_INVALIDA`. El backend borra la cookie en ambos
  casos.
- **Salida:** `POST /auth/logout` revoca solo la sesión actual;
  `POST /auth/logout-all` revoca todas las sesiones de BovedaWMS del usuario
  y no toca su sesión de Google. Deshabilitar la cuenta o restablecer la
  contraseña revoca todas sus sesiones.
- **Onboarding:** `POST /api/v1/empresa` reemite el JWT de la sesión actual
  con `empresaId` en la misma respuesta; el frontend refresca el usuario con
  `GET /auth/me`.

## Comportamiento en el cliente (`src/frontend/src/lib/api.ts` y `AuthProvider`)

1. `apiFetch` usa `credentials: 'include'` y propaga la cabecera
   `X-Sesion-Expira-En` a `AuthProvider`.
2. `AuthProvider` restaura la sesión al cargar con `GET /api/v1/auth/me`
   (un 401 sin sesión previa es normal y deja la app en `/login`).
3. **Temporizador por fecha absoluta:** programa una revisión al llegar a la
   fecha de expiración (revalidando como máximo cada 30 s) y también al
   volver a la pestaña (`visibilitychange`, `focus`, `pageshow`). Si el
   navegador congela el `setTimeout` en segundo plano, al volver se compara
   la fecha con el reloj y se cierra la sesión si ya venció.
4. **Sesión muerta:** ante un `401` en un endpoint protegido se limpia el
   usuario y la caché de React Query; `RequireRole` redirige a `/login`.
5. **React Query** no reintenta 401/403; el resto de errores sí.
6. **CSRF:** el frontend envía la cabecera `Origin` (la añade el navegador);
   el backend rechaza con `403 CSRF_ORIGEN_INVALIDO` las peticiones de
   escritura desde orígenes fuera de `Cors:Origenes`.

## Diagnosticar un 401 en consola

| Síntoma | Causa probable |
| --- | --- |
| 401 en `GET /auth/me` al cargar sin sesión | Benigno: no hay cookie; la app queda en `/login` |
| 401 `SESION_EXPIRADA` tras un rato sin usar la app | La inactividad superó los minutos configurados por la empresa; la cookie se borró y hay que entrar de nuevo |
| 401 `SESION_INVALIDA` en todas las peticiones | Sesión revocada (logout, logout-all, deshabilitar cuenta, cambio de contraseña) o cookie de otra sesión |
| Te saca al login al cerrar sesión en otro dispositivo | Alguien usó «Cerrar sesión en todos los dispositivos» o el Administrador deshabilitó/restableció la cuenta |
| Un 401 aislado y la siguiente consulta OK | La sesión caducó por inactividad justo antes; el 401 limpió la cookie y la app volvió a `/login` |

Revisión rápida en DevTools: pestaña Red → petición → cabecera
`X-Sesion-Expira-En` en la respuesta; Aplicación → Cookies →
`boveda_sesion` (`HttpOnly`, `SameSite=Lax`). En logs del backend:
`Sesión creada …`, `Sesión … expirada por inactividad` y
`HTTP IN/OUT`.

## Notas

- No existe renovación proactiva ni reintento tras refresh: el servidor
  renueva la cookie en cada respuesta autenticada que ya hace el frontend.
- Clientes que no sean navegador (pruebas, curl) deben enviar la cookie
  `boveda_sesion` manualmente; las peticiones sin cabecera `Origin` no se
  bloquean por CSRF.
- Multi-pestaña: comparten la cookie y el backend acepta cualquier token
  emitido dentro de la ventana de inactividad, por lo que ya no hay cierres
  masivos por peticiones concurrentes.
- Cambio de `minutos_inactividad_sesion`: aplica a las sesiones nuevas y a
  las existentes en su siguiente petición (se recalcula contra
  `ultima_actividad_en`).
