# Sesión y renovación del token — BovedaWMS

Nota operativa de la autenticación de la spec-001, corregida el 2026-12-18
tras detectar 401 en todas las consultas. El contrato vive en la spec-001 y
en `docs/architecture/estructura-frontend.md` («Autenticación en el frontend»);
aquí queda el flujo y cómo diagnosticar un 401.

## Cómo funciona hoy

- **Access token:** JWT de 60 minutos, solo en memoria (`lib/tokenStore.ts`).
  No se persiste en `localStorage` (ADR-0002). Un JWT no se «extiende»:
  renovar emite un token **nuevo** con otra hora de vida.
- **Refresh token:** cookie `HttpOnly` (`boveda_refresh`, 7 días deslizantes).
  El backend guarda solo el hash y **rota** en cada renovación (spec-001 CA-04).
- **Emisión:** solo al iniciar sesión (correo/Google), registrar el primer
  usuario y renovar con refresh. Las consultas normales **no** reciben token
  nuevo: solo mandan el que está en memoria.

## Renovación en el cliente (`src/frontend/src/lib/api.ts`)

1. **Proactiva:** antes de cada consulta, si al token le quedan ≤ 2 min
   (se lee `exp` del JWT sin verificar la firma), se renueva *antes* de
   consultar — en uso normal la consulta ni pasa por un 401.
2. **Reactiva:** ante un 401 inesperado, un intento de refresh + reintento
   de la petición original (una sola vez).
3. **Single-flight:** todas las renovaciones concurrentes comparten **una**
   promesa. Sin esto, dos refresh en paralelo con la misma cookie hacen que
   el segundo parezca reúso de token robado y el backend **revoca todas las
   sesiones del usuario** (CA-04). El bootstrap al cargar también usa esta
   vía, así el doble montaje de `StrictMode` en desarrollo no rota dos veces.
4. **Sesión muerta:** si el refresh no puede renovar, se limpia el token y el
   usuario (vía `registrarManejadorSesionExpirada` en `AuthProvider`) y la
   ruta protegida redirige a `/login`. Nunca quedar «logueado» con un token
   inservible.
5. **React Query** no reintenta 401/403 (un reintento con el mismo token solo
   repite el 401); el resto de errores mantiene los reintentos por defecto.

## Diagnosticar un 401 en consola

| Síntoma | Causa probable |
| --- | --- |
| 401 en `POST /auth/refresh` al cargar, sin sesión previa | Benigno: la sonda inicial busca cookie y no la hay; la app se queda en login |
| Un 401 y luego la consulta termina OK (200) | Token caducado; el reintento tras refresh funcionó |
| Todos los datos fallan con 401, seguir «logueado» | Cadena de refresh muerta (ver arriba): refresh previo devolvió 401 y la sesión no se limpió — corregido por 3 y 4 |
| Tras recargar (F5) te bota al login | La cookie de refresh caducó (7 días), fue revocada (logout, cambio de contraseña, otro dispositivo) o la cadena se revocó por reúso |

Revisión rápida en DevTools: pestaña Red → petición fallida → cabecera
`Authorization` presente y su `exp`; petición `POST /auth/refresh` previa y
cookie `boveda_refresh` en Aplicación → Cookies.

## Pendiente conocido

- **Multi-pestaña:** dos pestañas comparten la cookie pero no la memoria del
  token. Si una rota el refresh, la cadena de la otra puede quedar revocada
  por reúso (riesgo ya anotado en la spec-001). Mitigación futura si se
  observa: ventana de gracia en el backend ante reúso inmediato del token
  recién rotado. En la misma pestaña ya lo cubre el single-flight.
