# ADR-0002: Autenticación dual con Google y correo/contraseña mediante JWT

- Estado: Aceptado
- Fecha: 2026-12-17

## Contexto

BovedaWMS necesita autenticar tanto al personal interno (Fase 1) como, en
Fase 2, a clientes y transportistas. El responsable del proyecto ha definido
dos vías de acceso: inicio de sesión con **Google** y login tradicional con
**correo y contraseña**, en ambos casos con **JWT** como mecanismo de sesión
de la API REST.

## Opciones consideradas

1. Solo correo/contraseña: simple, pero descarta la comodidad de Google.
2. Solo Google: menos cuentas que gestionar, pero deja fuera a usuarios sin
   cuenta de Google y obliga a depender de un tercero para todo acceso.
3. **Dual (Google + correo/contraseña) con JWT propio**: dos vías de entrada
   sobre una misma cuenta de usuario, con sesión emitida por nuestro backend.

## Decisión

- Las cuentas de usuario se gestionan con ASP.NET Core Identity (hash seguro
  de contraseñas y soporte de proveedor externo).
- **Login tradicional:** correo + contraseña contra la cuenta registrada.
- **Login con Google:** flujo OAuth/OIDC contra el backend; si el correo
  verificado de Google ya existe como cuenta, se vincula automáticamente a
  esa cuenta (mismo usuario, sin duplicar).
- Tras cualquier vía de acceso, el backend emite **JWT propio**:
  - Access token de corta duración (≈1 hora) con claims de usuario, rol y
    empresa (`empresaId`).
  - Refresh token rotatorio, almacenado como hash en servidor y entregado en
    cookie `HttpOnly` + `Secure`; revocable al cerrar sesión.
- En el MVP **no hay registro público** ordinario: el Administrador crea
  las cuentas internas. **Excepción de bootstrap** (decisión del responsable,
  2026-12-17): el primer usuario del sistema —por correo o Google— se crea
  como Administrador **sin empresa**; la registra en el onboarding posterior
  al login (ADR-0006). A partir de ahí el registro se cierra. El alta de
  clientes/transportistas por registro se decidirá en la Fase 2.
- El reseteo de contraseña por correo queda fuera del MVP (sin sistema de
  notificaciones todavía): lo restablece el Administrador.
- Matización 2026-12-20 (ADR-0007): el **refresh token rotatorio** descrito
  arriba queda sustituido por la **sesión deslizante en cookie `HttpOnly`**
  (`boveda_sesion`), sin endpoint de refresh: el JWT de 1 h se renueva en
  cada respuesta autenticada contra una sesión en servidor con inactividad
  configurable por el Administrador. El resto de este ADR (autenticación
  dual, JWT propio, bootstrap sin empresa, secretos por entorno) sigue
  vigente. Ver `ADR-0007-sesion-deslizante-sin-refresh.md`.

- Todos los secretos (clave JWT, credenciales Google, cadena Neon) viven en
  variables de entorno, nunca en el repositorio.

## Consecuencias

- Positivo: una sola sesión (JWT) para frontend y API; Google reduce fricción
  sin imponerlo; el `empresaId` del token simplifica el aislamiento R-12.
- Coste: hay que operar dos vías de login y la vinculación de cuentas; la
  sesión emitida por el backend añade estado en servidor (tablas de sesiones
  y tokens; ver ADR-0007, que sustituye el refresh token inicial).
- Pendiente para Fase 2: registro de clientes/transportistas, verificación
  de correo y recuperación de contraseña por email.
