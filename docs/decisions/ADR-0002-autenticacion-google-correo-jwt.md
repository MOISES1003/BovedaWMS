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
  como Administrador de la Empresa Principal; a partir de ahí el registro
  se cierra. El alta de clientes/transportistas por registro se decidirá en
  la Fase 2.
- El reseteo de contraseña por correo queda fuera del MVP (sin sistema de
  notificaciones todavía): lo restablece el Administrador.
- Todos los secretos (clave JWT, credenciales Google, cadena Neon) viven en
  variables de entorno, nunca en el repositorio.

## Consecuencias

- Positivo: una sola sesión (JWT) para frontend y API; Google reduce fricción
  sin imponerlo; el `empresaId` del token simplifica el aislamiento R-12.
- Coste: hay que operar dos vías de login y la vinculación de cuentas; el
  refresh token añade estado en servidor (tabla de sesiones/refresh hashes).
- Pendiente para Fase 2: registro de clientes/transportistas, verificación
  de correo y recuperación de contraseña por email.
